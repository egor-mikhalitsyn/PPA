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
using PartnerPortal.Application.Knowledge;
using PartnerPortal.Application.Partners;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class KnowledgeApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Knowledge-test-2026!";

    [PostgresFact]
    public async Task DraftsAndHiddenCategoriesAreNotVisibleEvenByDirectLink()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin"); using var partner = await Login(factory, "vpsville");
        using var createdCategory = await Write(admin, "/api/admin/knowledge/categories", new { name = "Test topic", description = "Private", sortOrder = 20, isPublished = false });
        Assert.Equal(HttpStatusCode.OK, createdCategory.StatusCode);
        var category = (await createdCategory.Content.ReadFromJsonAsync<KnowledgeCategoryDto>())!;
        var request = new KnowledgeMaterialRequest { CategoryId = category.Id, Title = "Draft test", Summary = "Summary", Body = "Private material", IsPublished = false };
        using var created = await Write(admin, "/api/admin/knowledge", request); Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var material = (await created.Content.ReadFromJsonAsync<KnowledgeMaterialDto>())!;
        Assert.Equal(HttpStatusCode.NotFound, (await partner.GetAsync($"/api/knowledge/{material.Id}")).StatusCode);
        using var publish = await Write(admin, $"/api/admin/knowledge/{material.Id}", new KnowledgeMaterialRequest { CategoryId = category.Id, Title = request.Title, Summary = request.Summary, Body = request.Body, IsPublished = true }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await partner.GetAsync($"/api/knowledge/{material.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(partner, $"/api/knowledge/{material.Id}/favorite", null, HttpMethod.Put)).StatusCode);
        var list = (await partner.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>($"/api/knowledge?categoryId={category.Id}"))!;
        Assert.Empty(list.Items);
        using var reveal = await Write(admin, $"/api/admin/knowledge/categories/{category.Id}", new { category.Name, category.Description, category.SortOrder, isPublished = true }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, reveal.StatusCode);
        var visible = (await partner.GetFromJsonAsync<KnowledgeMaterialDto>($"/api/knowledge/{material.Id}"))!;
        Assert.Equal(request.Body, visible.Body); Assert.Null(visible.UpdatedBy);
        Assert.Equal("admin", (await admin.GetFromJsonAsync<KnowledgeMaterialDto>($"/api/admin/knowledge/{material.Id}"))!.UpdatedBy);
        Assert.True((await partner.GetAsync($"/api/knowledge/{material.Id}")).Headers.CacheControl!.NoStore);
    }

    [PostgresFact]
    public async Task SearchIncludesBodyTagsAndScriptsAndFavoritesBelongToCookieUser()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin"); using var partner = await Login(factory, "vpsville");
        var category = (await admin.GetFromJsonAsync<KnowledgeCategoryDto[]>("/api/admin/knowledge/categories"))!.First();
        var token = Guid.NewGuid().ToString("N");
        using var created = await Write(admin, "/api/admin/knowledge", new KnowledgeMaterialRequest { CategoryId = category.Id,
            Title = "Search example", Summary = "Example", Body = "Body " + token, Tags = ["unique-tag-" + token],
            Kind = "Script", Service = "SEO", Scenario = token, ShortScript = "[Имя], обсудим сайт?", LongScript = "Long script " + token, IsPublished = true });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var material = (await created.Content.ReadFromJsonAsync<KnowledgeMaterialDto>())!;
        var filtered = (await partner.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>($"/api/knowledge?search={token}&kind=Script&service=SEO&scenario={token}"))!;
        Assert.Equal(material.Id, Assert.Single(filtered.Items).Id);
        Assert.Equal(material.Id, Assert.Single((await partner.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>($"/api/knowledge?search=unique-tag-{token}"))!.Items).Id);
        using var noCsrf = await partner.PutAsync($"/api/knowledge/{material.Id}/favorite", null); Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.NoContent, (await Write(partner, $"/api/knowledge/{material.Id}/favorite?userId=1", null, HttpMethod.Put)).StatusCode);
        var favorites = (await partner.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>("/api/knowledge?favorites=true"))!;
        Assert.Contains(favorites.Items, m => m.Id == material.Id && m.IsFavorite);
        var login = "knowledge-" + token;
        using var createPartner = await Write(admin, "/api/admin/partners", new { name = login, login, password = Password, amoPartnerIdentifier = login });
        Assert.Equal(HttpStatusCode.Created, createPartner.StatusCode);
        using var other = await Login(factory, login);
        Assert.Empty((await other.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>("/api/knowledge?favorites=true&userId=1"))!.Items);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(partner, $"/api/knowledge/{material.Id}/favorite", null, HttpMethod.Delete)).StatusCode);
        Assert.False((await partner.GetFromJsonAsync<KnowledgeMaterialDto>($"/api/knowledge/{material.Id}"))!.IsFavorite);
    }

    [PostgresFact]
    public async Task RolesValidationAndPasswordRestrictionsAreEnforced()
    {
        await using var factory = Factory(); using var anonymous = Client(factory); using var admin = await Login(factory, "admin"); using var partner = await Login(factory, "vpsville");
        foreach (var path in new[] { "/api/knowledge", "/api/knowledge/categories", "/api/knowledge/filters", "/api/knowledge/1" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        foreach (var path in new[] { "/api/admin/knowledge", "/api/admin/knowledge/categories", "/api/admin/statuses", "/api/admin/audit" })
            Assert.Equal(HttpStatusCode.Forbidden, (await partner.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(partner, "/api/admin/partners/17/reset-password", new { password = "Forbidden-password!" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(partner, "/api/auth/change-password", new { password = "Forbidden-password!" })).StatusCode);
        using var loginAgain = await Login(factory, "vpsville"); Assert.Equal(HttpStatusCode.OK, (await loginAgain.GetAsync("/api/auth/me")).StatusCode);
        var category = (await admin.GetFromJsonAsync<KnowledgeCategoryDto[]>("/api/admin/knowledge/categories"))!.First();
        foreach (var invalid in new object[] {
            new { categoryId = category.Id, title = "Bad link", summary = "Text", body = "Text", sourceUrl = "javascript:alert(1)" },
            new { categoryId = category.Id, title = "Bad script", summary = "Text", body = "Text", kind = "Script" },
            new { categoryId = category.Id, title = "Bad tags", summary = "Text", body = "Text", tags = new[] { new string('x', 101) } }
        }) Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "/api/admin/knowledge", invalid)).StatusCode);
        foreach (var query in new[] { "page=0", "pageSize=101", "kind=invalid", "categoryId=0" })
            Assert.Equal(HttpStatusCode.BadRequest, (await partner.GetAsync("/api/knowledge?" + query)).StatusCode);
    }

    [PostgresFact]
    public async Task SeedHasAllTopicsAndTwelveScriptsAndNeverOverwritesEditorialChanges()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin"); using var partner = await Login(factory, "vpsville");
        Assert.True((await partner.GetFromJsonAsync<KnowledgeCategoryDto[]>("/api/knowledge/categories"))!.Length >= 8);
        var filters = (await partner.GetFromJsonAsync<KnowledgeFiltersDto>("/api/knowledge/filters"))!;
        Assert.Contains("SEO", filters.Services); Assert.Contains("GEO", filters.Services);
        Assert.Contains("Яндекс Директ", filters.Services); Assert.Contains("Допродажа", filters.Scenarios);
        Assert.True((await partner.GetFromJsonAsync<PagedResult<KnowledgeMaterialDto>>("/api/knowledge?kind=Script&pageSize=100"))!.TotalCount >= 12);
        await using var db = fixture.CreateContext(); var seeded = await db.KnowledgeMaterials.SingleAsync(m => m.SeedKey == "company");
        var original = seeded.Title; seeded.Title = "Editorial " + Guid.NewGuid().ToString("N"); seeded.IsPublished = false; await db.SaveChangesAsync();
        using var import = await Write(admin, "/api/admin/knowledge/seed", null); Assert.Equal(HttpStatusCode.OK, import.StatusCode);
        await db.Entry(seeded).ReloadAsync(); Assert.StartsWith("Editorial", seeded.Title); Assert.False(seeded.IsPublished);
        seeded.Title = original; seeded.IsPublished = true; await db.SaveChangesAsync();
    }

    [PostgresFact]
    public async Task ReactivationRequiresFreshLoginAndWritesAuditWithoutPassword()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin");
        var login = "activate-" + Guid.NewGuid().ToString("N");
        using var created = await Write(admin, "/api/admin/partners", new { name = login, login, password = Password, amoPartnerIdentifier = login });
        var partner = (await created.Content.ReadFromJsonAsync<PartnerAdminDto>())!; using var previous = await Login(factory, login);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"/api/admin/partners/{partner.Id}/deactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"/api/admin/partners/{partner.Id}/activate", null)).StatusCode);
        // No request was made with the old cookie while deactivated: it must still stay revoked.
        Assert.Equal(HttpStatusCode.Unauthorized, (await previous.GetAsync("/api/auth/me")).StatusCode);
        using var fresh = await Login(factory, login); Assert.Equal(HttpStatusCode.OK, (await fresh.GetAsync("/api/auth/me")).StatusCode);
        var audit = await admin.GetStringAsync("/api/admin/audit?pageSize=100");
        using var parsed = JsonDocument.Parse(audit);
        Assert.Contains(parsed.RootElement.GetProperty("items").EnumerateArray(), a => a.GetProperty("targetId").GetInt32() == partner.Id && a.GetProperty("actor").GetString() == "admin");
        Assert.DoesNotContain(Password, audit); Assert.DoesNotContain("passwordHash", audit, StringComparison.OrdinalIgnoreCase);
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        { ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "true", ["DevelopmentSeed:ExampleContent"] = "true", ["DevelopmentSeed:AdminPassword"] = Password, ["DevelopmentSeed:PartnerPassword"] = Password }));
        builder.ConfigureServices(s => { s.RemoveAll<IDataProtectionProvider>(); s.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider()); s.RemoveAll<DbContextOptions<PortalDbContext>>(); s.AddDbContext<PortalDbContext>(o => o.UseNpgsql(fixture.ConnectionString)); });
    });
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string login)
    { var client = Client(factory); using var response = await Write(client, "/api/auth/login", new { login, password = Password }); Assert.Equal(HttpStatusCode.OK, response.StatusCode); return client; }
    private static async Task<HttpResponseMessage> Write(HttpClient client, string path, object? body, HttpMethod? method = null)
    {
        using var csrf = await client.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!); return await client.SendAsync(request);
    }
}
