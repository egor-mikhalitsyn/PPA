using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Organizations;
using PartnerPortal.Api.Health;

namespace PartnerPortal.Api.Authentication;

public sealed class PortalCookieEvents(
    IPortalAuthenticationService authentication,
    ILogger<PortalCookieEvents> logger, IOrganizationContext? organization = null) : CookieAuthenticationEvents
{
    public const string PartnerClaim = "partner_id";
    public const string StampClaim = "session_stamp";
    public const string AccountItem = "PartnerPortal.CurrentAccount";
    public const string OrganizationClaim = "organization_id";

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<PublicHealthEndpoint>() is not null)
        {
            context.RejectPrincipal();
            return;
        }
        var principal = context.Principal;
        if (principal?.FindFirstValue(OrganizationClaim) != (organization?.Id ?? 1).ToString(CultureInfo.InvariantCulture))
        {
            // A tab for company A must not clear the valid cookie issued in a tab for company B.
            context.RejectPrincipal(); return;
        }
        var account = int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier),
            NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? await authentication.GetActiveAccountAsync(id, context.HttpContext.RequestAborted)
            : null;

        if (account is null
            || principal?.FindFirstValue(StampClaim) != account.SessionStamp
            || principal.FindFirstValue(ClaimTypes.Name) != account.User.Login
            || principal.FindFirstValue(ClaimTypes.Role) != account.User.Role
            || principal.FindFirstValue(PartnerClaim) != account.User.PartnerId?.ToString(CultureInfo.InvariantCulture))
        {
            logger.LogWarning("Authentication session rejected for user {UserId}", id);
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        context.HttpContext.Items[AccountItem] = account.User;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        logger.LogWarning("Unauthenticated access to {Path}", context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        logger.LogWarning("Forbidden access by user {UserId} to {Path}",
            context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
