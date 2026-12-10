using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Authentication;
using PartnerPortal.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class AdminPartnersApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Admin-test-password-2026!";
    private const string ReplacementPassword = "Replacement-password-2026!";

    [PostgresFact]
    public async Task AllAdminEndpointsRejectAnonymousAndPartnerUsers()
    {
        await using var factory = CreateFactory();
        using var anonymous = CreateClient(factory);
        using var partner = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(partner, "vpsville", Password)).StatusCode);
        var endpoints = new[]
        {
            (HttpMethod.Get, "/api/admin/partners"), (HttpMethod.Get, "/api/admin/partners/17"),
            (HttpMethod.Post, "/api/admin/partners"), (HttpMethod.Put, "/api/admin/partners/17"),
            (HttpMethod.Post, "/api/admin/partners/17/reset-password"), (HttpMethod.Post, "/api/admin/partners/17/deactivate")
        };
        foreach (var (method, path) in endpoints)
        {
            using var anonymousResponse = await anonymous.SendAsync(new HttpRequestMessage(method, path));
            using var partnerResponse = await partner.SendAsync(new HttpRequestMessage(method, path));
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, partnerResponse.StatusCode);
        }
    }

    [PostgresFact]
    public async Task AdminCreatesLinkedAccountWithHashedPasswordAndCanReadIt()
    {
        await using var factory = CreateFactory();
        using var client = await AdminClientAsync(factory);
        var request = NewPartner();
        using var response = await SendWithCsrfAsync(client, HttpMethod.Post, "/api/admin/partners", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
        Assert.True(dto.Id > 17);
        Assert.Equal(request.Login.ToLowerInvariant(), dto.Login);
        Assert.True(dto.IsActive);
        Assert.True(dto.UserIsActive);
        Assert.Equal($"/api/admin/partners/{dto.Id}", response.Headers.Location!.AbsolutePath);
        Assert.True(response.Headers.CacheControl!.NoStore);
        await AssertSafeResponseAsync(response);
        var fetched = await client.GetFromJsonAsync<PartnerAdminDto>(response.Headers.Location);
        Assert.Equal(dto.Id, fetched!.Id);

        await using var db = fixture.CreateContext();
        var stored = await db.Users.Include(u => u.Partner).SingleAsync(u => u.PartnerId == dto.Id);
        Assert.Equal(UserRole.Partner, stored.Role);
        Assert.Equal(dto.Id, stored.Partner!.Id);
        Assert.NotEqual(request.Password, stored.PasswordHash);
        Assert.Equal(PasswordVerification.Success, new UserPasswordService().Verify(stored, request.Password));

        using var partnerClient = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(partnerClient, dto.Login!, request.Password)).StatusCode);
        Assert.Equal(dto.Id, (await partnerClient.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!.PartnerId);
    }

    [PostgresFact]
    public async Task AdminCanSearchFilterAndPaginatePartners()
    {
        await using var factory = CreateFactory();
        using var client = await AdminClientAsync(factory);
        var firstRequest = NewPartner();
        var first = await CreatePartnerAsync(client, firstRequest);
        var secondRequest = NewPartner();
        var second = await CreatePartnerAsync(client, secondRequest);
        var byName = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>($"/api/admin/partners?search={firstRequest.Name.ToUpperInvariant()}&pageSize=1");
        Assert.Equal(first.Id, Assert.Single(byName!.Items).Id);
        Assert.Equal(1, byName.TotalCount);
        var byLogin = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>($"/api/admin/partners?search={first.Login}");
        Assert.Equal(first.Id, Assert.Single(byLogin!.Items).Id);
        var byIdentifier = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>($"/api/admin/partners?search={second.AmoPartnerIdentifier}");
        Assert.Equal(second.Id, Assert.Single(byIdentifier!.Items).Id);
        var beyond = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>("/api/admin/partners?page=2147483647&pageSize=100");
        Assert.Empty(beyond!.Items);
        Assert.True(beyond.TotalCount >= 3);
        Assert.Equal(HttpStatusCode.NoContent, (await SendWithCsrfAsync(client, HttpMethod.Post, $"/api/admin/partners/{second.Id}/deactivate", null)).StatusCode);
        var inactive = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>($"/api/admin/partners?isActive=false&search={second.Login}");
        Assert.Equal(second.Id, Assert.Single(inactive!.Items).Id);
        var active = await client.GetFromJsonAsync<PagedResult<PartnerAdminDto>>($"/api/admin/partners?isActive=true&search={second.Login}");
        Assert.Empty(active!.Items);
    }

    [PostgresFact]
    public async Task EditingPreservesAccountRolePasswordAndAssociationButRejectsOldSession()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var partner = await CreatePartnerAsync(admin, NewPartner());
        using var userClient = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(userClient, partner.Login!, Password)).StatusCode);
        await using var db = fixture.CreateContext();
        var oldUser = await db.Users.AsNoTracking().SingleAsync(u => u.PartnerId == partner.Id);
        var changedLogin = "EDITED-" + Guid.NewGuid().ToString("N");
        var request = new UpdatePartnerRequest
        {
            Name = "  Edited company  ", Login = changedLogin,
            AmoPartnerIdentifier = " changed-" + Guid.NewGuid().ToString("N") + " ", AmoTag = " "
        };
        using var response = await SendWithCsrfAsync(admin, HttpMethod.Put, $"/api/admin/partners/{partner.Id}", request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var edited = (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
        Assert.Equal("Edited company", edited.Name);
        Assert.Equal(changedLogin.ToLowerInvariant(), edited.Login);
        Assert.Equal(request.AmoPartnerIdentifier.Trim(), edited.AmoPartnerIdentifier);
        Assert.Null(edited.AmoTag);
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.PartnerId == partner.Id);
        Assert.Equal(oldUser.Id, user.Id);
        Assert.Equal(oldUser.PasswordHash, user.PasswordHash);
        Assert.Equal(UserRole.Partner, user.Role);
        Assert.True(user.IsActive);
        Assert.Equal(HttpStatusCode.Unauthorized, (await userClient.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(userClient, partner.Login!, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(userClient, edited.Login!, Password)).StatusCode);
    }

    [PostgresFact]
    public async Task DuplicatesReturn409AndNeverCreatePartialPartnerOrUser()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var first = await CreatePartnerAsync(admin, NewPartner());
        await using var db = fixture.CreateContext();
        var partnerCount = await db.Partners.CountAsync();
        var userCount = await db.Users.CountAsync();
        foreach (var conflict in new[] { "login", "identifier", "tag", "admin-login" })
        {
            var candidate = NewPartner();
            var duplicate = new CreatePartnerRequest
            {
                Name = candidate.Name, Password = candidate.Password,
                Login = conflict == "login" ? first.Login!.ToUpperInvariant() : conflict == "admin-login" ? "ADMIN" : candidate.Login,
                AmoPartnerIdentifier = conflict == "identifier" ? " " + first.AmoPartnerIdentifier + " " : candidate.AmoPartnerIdentifier,
                AmoTag = conflict == "tag" ? first.AmoTag : candidate.AmoTag
            };
            using var response = await SendWithCsrfAsync(admin, HttpMethod.Post, "/api/admin/partners", duplicate);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(409, json.RootElement.GetProperty("status").GetInt32());
            Assert.Equal(partnerCount, await db.Partners.CountAsync());
            Assert.Equal(userCount, await db.Users.CountAsync());
        }
    }

    [PostgresFact]
    public async Task ConflictingEditLeavesExistingPartnerUnchanged()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var first = await CreatePartnerAsync(admin, NewPartner());
        var second = await CreatePartnerAsync(admin, NewPartner());
        using var response = await SendWithCsrfAsync(admin, HttpMethod.Put, $"/api/admin/partners/{second.Id}", new UpdatePartnerRequest
        {
            Name = "Should not be saved", Login = first.Login!, AmoPartnerIdentifier = second.AmoPartnerIdentifier, AmoTag = second.AmoTag
        });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var stored = (await admin.GetFromJsonAsync<PartnerAdminDto>($"/api/admin/partners/{second.Id}"))!;
        Assert.Equal(second.Name, stored.Name);
        Assert.Equal(second.Login, stored.Login);
    }

    [PostgresFact]
    public async Task PasswordResetRevokesOldSessionAndChangesOnlyPartnerPassword()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var partner = await CreatePartnerAsync(admin, NewPartner());
        using var user = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(user, partner.Login!, Password)).StatusCode);
        using var reset = await SendWithCsrfAsync(admin, HttpMethod.Post, $"/api/admin/partners/{partner.Id}/reset-password", new { password = ReplacementPassword });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(user, partner.Login!, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(user, partner.Login!, ReplacementPassword)).StatusCode);
        Assert.Equal("Admin", (await admin.GetFromJsonAsync<CurrentUserDto>("/api/auth/me"))!.Role);
    }

    [PostgresFact]
    public async Task DeactivationIsSoftIdempotentAndEditingOrResettingDoesNotReactivate()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var partner = await CreatePartnerAsync(admin, NewPartner());
        using var user = CreateClient(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(user, partner.Login!, Password)).StatusCode);
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await SendWithCsrfAsync(admin, HttpMethod.Post, $"/api/admin/partners/{partner.Id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(user, partner.Login!, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendWithCsrfAsync(admin, HttpMethod.Put, $"/api/admin/partners/{partner.Id}", new UpdatePartnerRequest
        {
            Name = "Inactive edited company", Login = partner.Login!, AmoPartnerIdentifier = partner.AmoPartnerIdentifier, AmoTag = partner.AmoTag
        })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendWithCsrfAsync(admin, HttpMethod.Post, $"/api/admin/partners/{partner.Id}/reset-password", new { password = ReplacementPassword })).StatusCode);
        var stored = (await admin.GetFromJsonAsync<PartnerAdminDto>($"/api/admin/partners/{partner.Id}"))!;
        Assert.False(stored.IsActive);
        Assert.False(stored.UserIsActive);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(user, partner.Login!, ReplacementPassword)).StatusCode);
        await using var db = fixture.CreateContext();
        Assert.True(await db.Partners.AnyAsync(p => p.Id == partner.Id));
        Assert.False((await db.Users.SingleAsync(u => u.PartnerId == partner.Id)).IsActive);
    }

    [PostgresFact]
    public async Task MissingPartnerReturns404ForEveryIndividualOperation()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        const string path = "/api/admin/partners/2147483647";
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendWithCsrfAsync(admin, HttpMethod.Put, path, NewPartner())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendWithCsrfAsync(admin, HttpMethod.Post, path + "/reset-password", new { password = ReplacementPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendWithCsrfAsync(admin, HttpMethod.Post, path + "/deactivate", null)).StatusCode);
    }

    [PostgresFact]
    public async Task InvalidRequestsAreStructuredAndMutationsRequireCsrf()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        using var noCsrf = await admin.PostAsJsonAsync("/api/admin/partners", NewPartner());
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        using var invalid = await SendWithCsrfAsync(admin, HttpMethod.Post, "/api/admin/partners", new
        {
            name = " ", login = "invalid login", password = "weak", amoPartnerIdentifier = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var json = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out _));
        foreach (var query in new[] { "page=0", "pageSize=101", "pageSize=0", "search=" + new string('x', 201) })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/admin/partners?" + query)).StatusCode);
        var partner = await CreatePartnerAsync(admin, NewPartner());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendWithCsrfAsync(admin, HttpMethod.Post, $"/api/admin/partners/{partner.Id}/reset-password", new { password = "weak" })).StatusCode);
    }

    [PostgresFact]
    public async Task ExtraBrowserFieldsCannotCreateAnAdminOrAssignAnExistingPartner()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var candidate = NewPartner();
        using var response = await SendWithCsrfAsync(admin, HttpMethod.Post, "/api/admin/partners", new
        {
            candidate.Name, candidate.Login, candidate.Password, candidate.AmoPartnerIdentifier, candidate.AmoTag,
            role = "Admin", partnerId = 17, isActive = false, passwordHash = "browser-controlled"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var partner = (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
        Assert.NotEqual(17, partner.Id);
        await using var db = fixture.CreateContext();
        var user = await db.Users.SingleAsync(u => u.PartnerId == partner.Id);
        Assert.Equal(UserRole.Partner, user.Role);
        Assert.NotEqual("browser-controlled", user.PasswordHash);
        Assert.True(user.IsActive);
    }

    [PostgresFact]
    public async Task ConcurrentCreatesWithSameLoginCommitExactlyOnePartnerAndAccount()
    {
        await using var factory = CreateFactory();
        using var firstClient = await AdminClientAsync(factory);
        using var secondClient = await AdminClientAsync(factory);
        var firstRequest = NewPartner();
        var next = NewPartner();
        var secondRequest = new CreatePartnerRequest
        {
            Name = next.Name, Login = firstRequest.Login, Password = next.Password,
            AmoPartnerIdentifier = next.AmoPartnerIdentifier, AmoTag = next.AmoTag
        };
        await using var db = fixture.CreateContext();
        var partnerCount = await db.Partners.CountAsync();
        var userCount = await db.Users.CountAsync();
        var responses = await Task.WhenAll(
            SendWithCsrfAsync(firstClient, HttpMethod.Post, "/api/admin/partners", firstRequest),
            SendWithCsrfAsync(secondClient, HttpMethod.Post, "/api/admin/partners", secondRequest));
        try
        {
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal(partnerCount + 1, await db.Partners.CountAsync());
            Assert.Equal(userCount + 1, await db.Users.CountAsync());
        }
        finally { foreach (var response in responses) response.Dispose(); }
    }

    [PostgresFact]
    public async Task DevelopmentSeedDoesNotAddAnAccountAfterSeedLoginIsRenamed()
    {
        await using var factory = CreateFactory();
        using var admin = await AdminClientAsync(factory);
        var original = (await admin.GetFromJsonAsync<PartnerAdminDto>("/api/admin/partners/17"))!;
        var changedLogin = "renamed-" + Guid.NewGuid().ToString("N");
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await SendWithCsrfAsync(admin, HttpMethod.Put, "/api/admin/partners/17", new UpdatePartnerRequest
            {
                Name = original.Name, Login = changedLogin, AmoPartnerIdentifier = original.AmoPartnerIdentifier, AmoTag = original.AmoTag
            })).StatusCode);
            await using var db = fixture.CreateContext();
            var seeder = new DevelopmentSeeder(db, new UserPasswordService(), Options.Create(new DevelopmentSeedOptions
            {
                Enabled = true, AdminPassword = Password, PartnerPassword = Password
            }), factory.Services.GetRequiredService<IHostEnvironment>(), NullLogger<DevelopmentSeeder>.Instance);
            await seeder.SeedAsync(default);
            var user = Assert.Single(await db.Users.Where(u => u.PartnerId == 17).ToListAsync());
            Assert.Equal(changedLogin, user.Login);
        }
        finally
        {
            await using var db = fixture.CreateContext();
            var user = await db.Users.SingleAsync(u => u.PartnerId == 17);
            user.Login = original.Login!;
            await db.SaveChangesAsync();
        }
    }

    private WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "true",
            ["DevelopmentSeed:AdminPassword"] = Password, ["DevelopmentSeed:PartnerPassword"] = Password
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<PortalDbContext>>();
            services.AddDbContext<PortalDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
        });
    });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<HttpClient> AdminClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = CreateClient(factory);
        using var response = await LoginAsync(client, "admin", Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static CreatePartnerRequest NewPartner()
    {
        var unique = Guid.NewGuid().ToString("N");
        return new CreatePartnerRequest { Name = "Company-" + unique, Login = "Partner-" + unique, Password = Password,
            AmoPartnerIdentifier = "identifier-" + unique, AmoTag = "PARTNER_" + unique };
    }

    private static async Task<PartnerAdminDto> CreatePartnerAsync(HttpClient client, CreatePartnerRequest request)
    {
        using var response = await SendWithCsrfAsync(client, HttpMethod.Post, "/api/admin/partners", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string login, string password) =>
        SendWithCsrfAsync(client, HttpMethod.Post, "/api/auth/login", new { login, password });

    private static async Task<HttpResponseMessage> SendWithCsrfAsync(HttpClient client, HttpMethod method, string path, object? body)
    {
        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        csrfResponse.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await csrfResponse.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!);
        return await client.SendAsync(request);
    }

    private static async Task AssertSafeResponseAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sessionStamp", body, StringComparison.OrdinalIgnoreCase);
    }
}
