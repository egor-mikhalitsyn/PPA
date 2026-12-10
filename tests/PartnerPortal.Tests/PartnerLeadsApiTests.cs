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
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class PartnerLeadsApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Lead-test-password-2026!";

    [PostgresFact]
    public async Task PartnerSeesOnlyOwnDealsDespiteInjectedPartnerId()
    {
        await using var factory = Factory(); using var client = await Login(factory, "vpsville");
        var page = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?partnerId=18"))!;
        Assert.Equal(6, page.TotalCount); Assert.All(page.Items, l => Assert.InRange(l.Id, 17001, 17006));
        using var foreign = await client.GetAsync("/api/leads/18001?partnerId=18");
        using var missing = await client.GetAsync("/api/leads/999999");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode); Assert.Equal(missing.StatusCode, foreign.StatusCode);
        var own = (await client.GetFromJsonAsync<PartnerLeadDto>("/api/leads/17001"))!;
        Assert.Equal("Обсуждение", own.Status);
        var json = await client.GetStringAsync("/api/leads/17001");
        using var parsed = JsonDocument.Parse(json);
        Assert.Equal(new[] { "createdAt", "customerName", "id", "price", "service", "status", "updatedAt" },
            parsed.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
        Assert.DoesNotContain("Переговоры", json);
        Assert.True((await client.GetAsync("/api/leads")).Headers.CacheControl!.NoStore);
    }

    [PostgresFact]
    public async Task SecondPartnerAndAdminViewsRemainScoped()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin");
        var name = "partner-" + Guid.NewGuid().ToString("N");
        using var create = await Mutate(admin, "/api/admin/partners", new { name, login = name, password = Password, amoPartnerIdentifier = "18", amoTag = "PARTNER_X" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var second = (await create.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
        using var client = await Login(factory, name);
        var page = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?partnerId=17"))!;
        Assert.Equal(4, page.TotalCount); Assert.All(page.Items, l => Assert.InRange(l.Id, 18001, 18004));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/leads/17001")).StatusCode);
        var dashboard = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard"))!;
        Assert.Equal((4, 2, 1), (dashboard.TotalLeads, dashboard.ActiveLeads, dashboard.WonDeals));
        var view = (await admin.GetFromJsonAsync<PagedResult<PartnerLeadDto>>($"/api/admin/partners/{second.Id}/leads"))!;
        Assert.Equal(4, view.TotalCount);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/admin/partners/{second.Id}/leads/17001")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/partners/999999/leads")).StatusCode);
    }

    [PostgresFact]
    public async Task DashboardFiltersSearchDatesAndPaginationAreConsistent()
    {
        await using var factory = Factory(); using var client = await Login(factory, "vpsville");
        var dashboard = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard"))!;
        Assert.Equal((6, 3, 2), (dashboard.TotalLeads, dashboard.ActiveLeads, dashboard.WonDeals));
        Assert.Equal(1, dashboard.LostDeals);
        Assert.Equal(33.3m, dashboard.ConversionRate);
        Assert.Equal(new[] { 0, 0, 0, 0, 5, 1 }, dashboard.LeadDynamics.Select(m => m.Leads));
        Assert.Equal(new DateOnly(2026, 5, 1), dashboard.LeadDynamics.First().Month);
        Assert.Equal(new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc), dashboard.LastLeadUpdatedAt);
        Assert.Equal(5, dashboard.RecentLeads.Count);
        var filtered = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?search=VECTOR&service=GEO&status=" + Uri.EscapeDataString("Предложение отправлено") + "&dateFrom=2026-09-28&dateTo=2026-09-28"))!;
        Assert.Equal(17002, Assert.Single(filtered.Items).Id);
        var first = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?pageSize=2"))!;
        var second = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?page=2&pageSize=2"))!;
        Assert.Equal(6, second.TotalCount); Assert.Empty(first.Items.Select(l => l.Id).Intersect(second.Items.Select(l => l.Id)));
        var outOfRange = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?page=2147483647&pageSize=100"))!;
        Assert.Empty(outOfRange.Items); Assert.Equal(6, outOfRange.TotalCount);
        var filters = (await client.GetFromJsonAsync<LeadFiltersDto>("/api/leads/filters"))!;
        Assert.Equal(new[] { "GEO", "SEO" }, filters.Services); Assert.Contains("Успешно", filters.Statuses);
        var oldest = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?sort=oldest&pageSize=2"))!;
        Assert.Equal(new long[] { 17006, 17005 }, oldest.Items.Select(l => l.Id));
        var value = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?sort=value"))!;
        Assert.Equal(17003, value.Items.First().Id); Assert.Equal(17004, value.Items.Last().Id);
        foreach (var query in new[] { "page=0", "pageSize=101", "sort=invalid", "dateFrom=2026-10-01&dateTo=2026-09-01", "dateFrom=invalid", "search=" + new string('x', 201) })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/leads?" + query)).StatusCode);
    }

    [PostgresFact]
    public async Task HiddenStatusIsExcludedEverywhereAndUnmappedStatusUsesSafeFallback()
    {
        await using var factory = Factory(); using var client = await Login(factory, "vpsville");
        await using var db = fixture.CreateContext();
        var hidden = await db.StatusMappings.SingleAsync(s => s.AmoStatusId == 142);
        var unmapped = await db.StatusMappings.SingleAsync(s => s.AmoStatusId == 1002);
        hidden.IsVisible = false; db.StatusMappings.Remove(unmapped); await db.SaveChangesAsync();
        try
        {
            var page = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads"))!;
            Assert.Equal(4, page.TotalCount); Assert.DoesNotContain(page.Items, l => l.Id is 17003 or 17006);
            var dashboard = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard"))!;
            Assert.Equal((4, 3, 0), (dashboard.TotalLeads, dashboard.ActiveLeads, dashboard.WonDeals));
            Assert.Equal(0, dashboard.ConversionRate); Assert.Equal(1, dashboard.LostDeals);
            Assert.Equal(4, dashboard.LeadDynamics.Sum(m => m.Leads));
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/leads/17003")).StatusCode);
            Assert.Equal("В обработке", (await client.GetFromJsonAsync<PartnerLeadDto>("/api/leads/17001"))!.Status);
            var filters = (await client.GetFromJsonAsync<LeadFiltersDto>("/api/leads/filters"))!;
            Assert.DoesNotContain("Успешно", filters.Statuses); Assert.Contains("В обработке", filters.Statuses);
        }
        finally { hidden.IsVisible = true; db.StatusMappings.Add(new StatusMapping { AmoStatusId = unmapped.AmoStatusId, PublicName = unmapped.PublicName }); await db.SaveChangesAsync(); }
    }

    [PostgresFact]
    public async Task RolePoliciesProtectAllLeadRoutes()
    {
        await using var factory = Factory(); using var anonymous = Client(factory); using var partner = await Login(factory, "vpsville"); using var admin = await Login(factory, "admin");
        foreach (var path in new[] { "/api/leads", "/api/leads/filters", "/api/leads/17001", "/api/dashboard" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(path)).StatusCode);
        }
        foreach (var path in new[] { "/api/admin/partners/17/leads", "/api/admin/partners/17/leads/filters", "/api/admin/partners/17/leads/17001", "/api/admin/partners/17/dashboard" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await partner.GetAsync(path)).StatusCode);
        }
    }

    [PostgresFact]
    public async Task EmptyPartnerHasZeroConversionAndSixEmptyMonths()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin");
        var unique = Guid.NewGuid().ToString("N");
        using var create = await Mutate(admin, "/api/admin/partners", new { name = unique, login = unique, password = Password, amoPartnerIdentifier = unique });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var partner = (await create.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
        var dashboard = (await admin.GetFromJsonAsync<DashboardDto>($"/api/admin/partners/{partner.Id}/dashboard"))!;
        Assert.Equal(0, dashboard.TotalLeads); Assert.Equal(0, dashboard.ConversionRate);
        Assert.Equal(0, dashboard.LostDeals); Assert.Null(dashboard.LastLeadUpdatedAt);
        Assert.Equal(6, dashboard.LeadDynamics.Count); Assert.All(dashboard.LeadDynamics, m => Assert.Equal(0, m.Leads));
    }

    [PostgresFact]
    public async Task SharedDashboardPeriodControlsMetricsRecentDealsAndChart()
    {
        await using var factory = Factory(); using var client = await Login(factory, "vpsville");
        var month = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard?period=month"))!;
        Assert.Equal((1, 1, 0), (month.TotalLeads, month.ActiveLeads, month.WonDeals));
        Assert.Equal(0, month.ConversionRate); Assert.Single(month.RecentLeads); Assert.Equal(1, Assert.Single(month.LeadDynamics).Leads);
        Assert.Equal(1, month.StatusCounts!.Sum(s => s.Count)); Assert.NotNull(month.FetchedAt);
        var september = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard?period=custom&dateFrom=2026-09-01&dateTo=2026-09-30"))!;
        Assert.Equal((5, 2, 2), (september.TotalLeads, september.ActiveLeads, september.WonDeals));
        Assert.Equal(40, september.ConversionRate); Assert.Equal(5, Assert.Single(september.LeadDynamics).Leads);
        Assert.All(september.RecentLeads, l => Assert.Equal(9, l.CreatedAt.Month));
        var successful = (await client.GetFromJsonAsync<PagedResult<PartnerLeadDto>>("/api/leads?category=won"))!;
        Assert.Equal(2, successful.TotalCount); Assert.All(successful.Items, l => Assert.Equal("Успешно", l.Status));
        foreach (var query in new[] { "period=invalid", "period=custom", "period=custom&dateFrom=2026-10-01&dateTo=2026-09-01", "period=custom&dateFrom=2000-01-01&dateTo=2026-09-01" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/dashboard?" + query)).StatusCode);
    }

    [PostgresFact]
    public async Task ConfiguredStatusCategoryControlsMetricsAndOrder()
    {
        await using var factory = Factory(); using var client = await Login(factory, "vpsville");
        await using var db = fixture.CreateContext(); var status = await db.StatusMappings.SingleAsync(s => s.AmoStatusId == 1002);
        var originalCategory = status.Category; var originalOrder = status.SortOrder;
        status.Category = "Won"; status.SortOrder = 999; await db.SaveChangesAsync();
        try
        {
            var dashboard = (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard"))!;
            Assert.Equal(3, dashboard.WonDeals); Assert.Equal(2, dashboard.ActiveLeads); Assert.Equal(50, dashboard.ConversionRate);
            var stages = (await client.GetFromJsonAsync<LeadFiltersDto>("/api/leads/filters"))!.Stages!;
            Assert.Equal("Обсуждение", stages.Last());
        }
        finally { status.Category = originalCategory; status.SortOrder = originalOrder; await db.SaveChangesAsync(); }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 10, 4, 12, 0, 0, TimeSpan.Zero);
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "true",
            ["DevelopmentSeed:AdminPassword"] = Password, ["DevelopmentSeed:PartnerPassword"] = Password
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(new FixedClock());
            services.RemoveAll<IDataProtectionProvider>(); services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<PortalDbContext>>(); services.AddDbContext<PortalDbContext>(options => options.UseNpgsql(fixture.ConnectionString));
        });
    });
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string login)
    {
        var client = Client(factory); using var response = await Mutate(client, "/api/auth/login", new { login, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); return client;
    }
    private static async Task<HttpResponseMessage> Mutate(HttpClient client, string path, object body)
    {
        using var csrf = await client.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!); return await client.SendAsync(request);
    }
}
