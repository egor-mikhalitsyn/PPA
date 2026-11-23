using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Organizations;

namespace PartnerPortal.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(
    IPortalAuthenticationService authentication,
    IOrganizationContext organization,
    IAntiforgery antiforgery,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Get a CSRF token before login or any modifying request. Refresh it after login.</summary>
    [AllowAnonymous]
    [HttpGet("csrf")]
    public ActionResult<CsrfTokenDto> Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new CsrfTokenDto(tokens.RequestToken!, "X-CSRF-TOKEN"));
    }

    /// <summary>Authenticate and issue an HTTP-only session cookie.</summary>
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<CurrentUserDto>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var account = await authentication.AuthenticateAsync(request, cancellationToken);
        if (account is null)
        {
            logger.LogWarning("Login failed");
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid login or password.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.User.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, account.User.Login),
            new(ClaimTypes.Role, account.User.Role),
            new(PortalCookieEvents.StampClaim, account.SessionStamp)
            ,new(PortalCookieEvents.OrganizationClaim, organization.Id.ToString(CultureInfo.InvariantCulture))
        };
        if (account.User.PartnerId is { } partnerId)
            claims.Add(new Claim(PortalCookieEvents.PartnerClaim, partnerId.ToString(CultureInfo.InvariantCulture)));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
        logger.LogInformation("Login succeeded for user {UserId}", account.User.Id);
        return Ok(account.User);
    }

    /// <summary>Delete the current browser session cookie. Requires a CSRF token.</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        logger.LogInformation("Logout for user {UserId}", User.FindFirstValue(ClaimTypes.NameIdentifier));
        return NoContent();
    }

    /// <summary>Get the authenticated user, without password hashes or session material.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<CurrentUserDto> Me() => Ok((CurrentUserDto)HttpContext.Items[PortalCookieEvents.AccountItem]!);
}

public sealed record CsrfTokenDto(string Token, string HeaderName);
