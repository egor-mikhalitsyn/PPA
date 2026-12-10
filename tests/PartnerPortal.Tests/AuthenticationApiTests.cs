using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Authentication;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class AuthenticationApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Integration-password-2026!";

    [PostgresFact]
    public async Task LoginMeLogoutRoundTripUsesSafeHttpOnlyCookie()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        using var login = await LoginAsync(client, "vpsville", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("PartnerPortal.Session=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        var raw = await login.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stamp", raw, StringComparison.OrdinalIgnoreCase);
        using var json = JsonDocument.Parse(raw);
        Assert.Equal(4, json.RootElement.EnumerateObject().Count());
        Assert.Equal(17, json.RootElement.GetProperty("partnerId").GetInt32());

        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal("vpsville", (await me.Content.ReadFromJsonAsync<CurrentUserDto>())!.Login);
        Assert.True(me.Headers.CacheControl!.NoStore);
        using var logout = await PostWithCsrfAsync(client, "/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [PostgresFact]
    public async Task FailedLoginsDoNotIssueSessionAndDoNotRevealWhetherLoginExists()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var known = await LoginAsync(client, "vpsville", "invalid-password");
        using var unknown = await LoginAsync(client, "unknown", "invalid-password");
        Assert.Equal(HttpStatusCode.Unauthorized, known.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.DoesNotContain(known.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            value => value.StartsWith("PartnerPortal.Session=", StringComparison.Ordinal));
        using var knownBody = JsonDocument.Parse(await known.Content.ReadAsStringAsync());
        using var unknownBody = JsonDocument.Parse(await unknown.Content.ReadAsStringAsync());
        Assert.Equal(knownBody.RootElement.GetProperty("title").GetString(), unknownBody.RootElement.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [PostgresFact]
    public async Task InactiveUserAndPartnerAreRejectedAtLogin()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        foreach (var disablePartner in new[] { false, true })
        {
            var user = await CreateUserAsync();
            await using var db = fixture.CreateContext();
            var stored = await db.Users.Include(u => u.Partner).SingleAsync(u => u.Id == user.Id);
            if (disablePartner) stored.Partner!.IsActive = false;
            else stored.IsActive = false;
            await db.SaveChangesAsync();
            using var response = await LoginAsync(client, user.Login, Password);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [PostgresFact]
    public async Task BackendEnforcesRoles()
    {
        await using var factory = CreateFactory();
        using var partnerClient = CreateClient(factory);
        using var adminClient = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(partnerClient, "vpsville", Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await partnerClient.GetAsync("/test-only/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await partnerClient.GetAsync("/test-only/partner")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(adminClient, "admin", Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/test-only/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.GetAsync("/test-only/partner")).StatusCode);
        var admin = await adminClient.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");
        Assert.Null(admin!.PartnerId);
    }

    [PostgresFact]
    public async Task ExistingCookieIsRejectedAfterAccountChanges()
    {
        await using var factory = CreateFactory();
        foreach (var change in new[] { "user", "partner", "password", "role", "association" })
        {
            using var client = CreateClient(factory);
            var user = await CreateUserAsync();
            Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, user.Login, Password)).StatusCode);
            await using var db = fixture.CreateContext();
            var stored = await db.Users.Include(u => u.Partner).SingleAsync(u => u.Id == user.Id);
            switch (change)
            {
                case "user": stored.IsActive = false; break;
                case "partner": stored.Partner!.IsActive = false; break;
                case "password": stored.PasswordHash = new UserPasswordService().Hash(stored, "Changed-password-2026!"); break;
                case "role": stored.Role = UserRole.Admin; stored.PartnerId = null; stored.Partner = null; break;
                case "association":
                    stored.Partner = new Partner { OrganizationId = stored.OrganizationId, Name = "Replacement", AmoPartnerIdentifier = Guid.NewGuid().ToString("N") };
                    break;
            }
            await db.SaveChangesAsync();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }

    [PostgresFact]
    public async Task CsrfProtectionCoversLoginAndLogoutAndRequiresTokenRefreshAfterLogin()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var body = new { login = "vpsville", password = Password };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", body)).StatusCode);
        var anonymousToken = await GetCsrfAsync(client);
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(body) };
        loginRequest.Headers.Add("X-CSRF-TOKEN", anonymousToken);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(loginRequest)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        using var staleRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        staleRequest.Headers.Add("X-CSRF-TOKEN", anonymousToken);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(staleRequest)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await PostWithCsrfAsync(client, "/api/auth/logout", null)).StatusCode);
    }

    [PostgresFact]
    public async Task InvalidInputsReturnStructuredValidationErrors()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var response = await PostWithCsrfAsync(client, "/api/auth/login", new { login = "", password = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out _));
    }

    [PostgresFact]
    public async Task LoginAttemptsAreRateLimited()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, "unknown", "invalid-password")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await LoginAsync(client, "unknown", "invalid-password")).StatusCode);
    }

    [PostgresFact]
    public async Task ForgedCookieIsRejected()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", "PartnerPortal.Session=forged-admin-ticket");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [PostgresFact]
    public async Task ProductionCookiesAreSecure()
    {
        var user = await CreateUserAsync();
        await using var factory = CreateFactory("Production", seed: false);
        using var client = CreateClient(factory);
        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, csrfResponse.StatusCode);
        var cookie = csrfResponse.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("PartnerPortal.Csrf=", StringComparison.Ordinal));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        using var login = await LoginAsync(client, user.Login, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains("secure", login.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("PartnerPortal.Session=", StringComparison.Ordinal)), StringComparison.OrdinalIgnoreCase);
    }

    [PostgresFact]
    public async Task SeederIsIdempotentAndLeavesExistingPasswordsIntact()
    {
        await using var firstFactory = CreateFactory();
        using var firstClient = CreateClient(firstFactory);
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/health")).StatusCode);
        await using var db = fixture.CreateContext();
        var before = await db.Users.SingleAsync(u => u.Login == "admin");
        var count = await db.Users.CountAsync();
        await using var secondFactory = CreateFactory();
        using var secondClient = CreateClient(secondFactory);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.GetAsync("/health")).StatusCode);
        db.ChangeTracker.Clear();
        Assert.Equal(count, await db.Users.CountAsync());
        Assert.Equal(before.PasswordHash, (await db.Users.SingleAsync(u => u.Login == "admin")).PasswordHash);
        var partner = new Partner { Name = "After seed", AmoPartnerIdentifier = Guid.NewGuid().ToString("N") };
        db.Partners.Add(partner);
        await db.SaveChangesAsync();
        Assert.True(partner.Id > 17);
    }

    private WebApplicationFactory<Program> CreateFactory(string environment = "Development", bool seed = true) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Portal:ApplyMigrationsOnStartup"] = "false",
                ["DevelopmentSeed:Enabled"] = seed.ToString(),
                ["DevelopmentSeed:AdminPassword"] = Password,
                ["DevelopmentSeed:PartnerPassword"] = Password
            }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDataProtectionProvider>();
                services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
                services.RemoveAll<DbContextOptions<PortalDbContext>>();
                services.AddDbContext<PortalDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
                services.AddControllers().AddApplicationPart(typeof(AuthorizationTestController).Assembly);
            });
        });

    private async Task<User> CreateUserAsync()
    {
        await using var db = fixture.CreateContext();
        var user = new User
        {
            Login = "test-" + Guid.NewGuid().ToString("N"), Role = UserRole.Partner,
            Partner = new Partner { Name = "Test partner", AmoPartnerIdentifier = Guid.NewGuid().ToString("N") }
        };
        user.PasswordHash = new UserPasswordService().Hash(user, Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string login, string password) =>
        PostWithCsrfAsync(client, "/api/auth/login", new { login, password });

    private static async Task<string> GetCsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> PostWithCsrfAsync(HttpClient client, string path, object? body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.Add("X-CSRF-TOKEN", await GetCsrfAsync(client));
        return await client.SendAsync(request);
    }
}

// Test-only endpoints verify role policies without shipping placeholder Admin/Partner APIs.
[ApiController]
public sealed class AuthorizationTestController : ControllerBase
{
    [Authorize(Policy = "Admin")]
    [HttpGet("/test-only/admin")]
    public IActionResult Admin() => Ok();

    [Authorize(Policy = "Partner")]
    [HttpGet("/test-only/partner")]
    public IActionResult Partner() => Ok();
}
