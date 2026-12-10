using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Api.Health;
using PartnerPortal.Application.Authentication;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class PortalCookieEventsTests
{
    [Fact]
    public async Task PublicHealthProbeWithCookieDoesNotQueryUserDatabase()
    {
        var http = new DefaultHttpContext();
        http.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
            new EndpointMetadataCollection(new PublicHealthEndpoint()), "Health"));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "17")], CookieAuthenticationDefaults.AuthenticationScheme));
        var scheme = new AuthenticationScheme(CookieAuthenticationDefaults.AuthenticationScheme, null, typeof(CookieAuthenticationHandler));
        var context = new CookieValidatePrincipalContext(http, scheme, new CookieAuthenticationOptions(),
            new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme));
        var events = new PortalCookieEvents(new UnavailableAuthenticationService(), NullLogger<PortalCookieEvents>.Instance);

        await events.ValidatePrincipal(context);

        Assert.Null(context.Principal);
    }

    private sealed class UnavailableAuthenticationService : IPortalAuthenticationService
    {
        public Task<AuthenticatedAccount?> AuthenticateAsync(LoginRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The health probe must not authenticate.");
        public Task<AuthenticatedAccount?> GetActiveAccountAsync(int userId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The database is unavailable.");
    }
}
