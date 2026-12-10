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
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Leads;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.AmoCrm;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class ChannelDashboardApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Channel-test-password-2026!";

    [PostgresFact]
    public async Task NetworkTotalsUseWeightedConversionAndOneSharedPeriod()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin");
        await EnsurePartners();
        var d = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard"))!;
        Assert.Equal((10, 5, 3, 2), (d.TotalLeads, d.ActiveLeads, d.WonDeals, d.LostDeals));
        Assert.Equal(30m, d.ConversionRate); // 3 / 10, not average(33.3%, 25%).
        Assert.Equal(2, d.PartnersWithLeads); Assert.Equal(d.TotalPartners, d.LoadedPartners); Assert.True(d.IsMock);
        Assert.Equal(10, d.LeadDynamics.Sum(m => m.Leads)); Assert.Equal(10, d.StatusCounts.Sum(s => s.Count));
        Assert.Equal("VPSville", d.Partners.First().Name);
        var month = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard?period=month"))!;
        Assert.Equal((2, 2, 0, 0), (month.TotalLeads, month.ActiveLeads, month.WonDeals, month.LostDeals));
        Assert.Equal(new DateOnly(2026, 10, 1), month.PeriodFrom); Assert.Single(month.LeadDynamics);
        var september = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard?period=custom&dateFrom=2026-09-01&dateTo=2026-09-30"))!;
        Assert.Equal(8, september.TotalLeads); Assert.Equal(37.5m, september.ConversionRate);
        Assert.Equal(8, Assert.Single(september.LeadDynamics).Leads);
        Assert.True((await admin.GetAsync("/api/admin/dashboard")).Headers.CacheControl!.NoStore);
        foreach (var query in new[] { "period=invalid", "period=custom", "period=custom&dateFrom=2026-10-01&dateTo=2026-09-01" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/admin/dashboard?" + query)).StatusCode);
    }

    [PostgresFact]
    public async Task FailedCrmPartnerIsMarkedUnavailableRatherThanReportingZeroSales()
    {
        await using var factory = Factory(partial: true); using var admin = await Login(factory, "admin");
        await EnsurePartners();
        var d = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard"))!;
        Assert.Equal(6, d.TotalLeads); Assert.Equal(33.3m, d.ConversionRate); Assert.Equal(d.TotalPartners - 1, d.LoadedPartners);
        var failed = Assert.Single(d.Partners, p => p.Name == "Partner X");
        Assert.False(failed.Available); Assert.Null(failed.TotalLeads); Assert.Null(failed.WonDeals); Assert.Null(failed.ConversionRate);
    }

    [PostgresFact]
    public async Task InactivePartnerHistoryIsRetainedAndHiddenStagesAreConsistent()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin"); await EnsurePartners();
        await using var db = fixture.CreateContext();
        var partner = await db.Partners.SingleAsync(p => p.AmoPartnerIdentifier == "18");
        var status = await db.StatusMappings.SingleAsync(s => s.AmoStatusId == 142);
        partner.IsActive = false; status.IsVisible = false; await db.SaveChangesAsync();
        try
        {
            var d = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard"))!;
            Assert.Equal(7, d.TotalLeads); Assert.Equal(0, d.WonDeals); Assert.Equal(0m, d.ConversionRate);
            Assert.Equal(7, d.LeadDynamics.Sum(m => m.Leads)); Assert.Equal(7, d.StatusCounts.Sum(s => s.Count));
            Assert.DoesNotContain(d.StatusCounts, s => s.Category == "Won");
            var row = Assert.Single(d.Partners, p => p.Id == partner.Id); Assert.False(row.IsActive); Assert.Equal(3, row.TotalLeads);
        }
        finally { partner.IsActive = true; status.IsVisible = true; await db.SaveChangesAsync(); }
    }

    [PostgresFact]
    public async Task OnlyAdminCanSeeTheWholeChannel()
    {
        await using var factory = Factory(); using var anonymous = Client(factory); using var partner = await Login(factory, "vpsville");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await partner.GetAsync("/api/admin/dashboard?partnerId=17")).StatusCode);
        using var admin = await Login(factory, "admin");
        var empty = (await admin.GetFromJsonAsync<ChannelDashboardDto>("/api/admin/dashboard?period=custom&dateFrom=2025-01-01&dateTo=2025-01-31"))!;
        Assert.Equal(0, empty.TotalLeads); Assert.Equal(0m, empty.ConversionRate);
        Assert.Equal(0, Assert.Single(empty.LeadDynamics).Leads);
    }

    private async Task EnsurePartners()
    {
        await using var db = fixture.CreateContext();
        if (!await db.Partners.AnyAsync(p => p.AmoPartnerIdentifier == "18"))
        {
            db.Partners.Add(new() { Name = "Partner X", AmoPartnerIdentifier = "18", AmoTag = "PARTNER_X" });
            db.Partners.Add(new() { Name = "Empty partner", AmoPartnerIdentifier = "channel-empty" });
            await db.SaveChangesAsync();
        }
    }
    private sealed class FixedClock : TimeProvider
    { public override DateTimeOffset GetUtcNow() => new(2026, 10, 4, 12, 0, 0, TimeSpan.Zero); }
    private WebApplicationFactory<Program> Factory(bool partial = false) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        { ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "true", ["DevelopmentSeed:AdminPassword"] = Password, ["DevelopmentSeed:PartnerPassword"] = Password }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(new FixedClock());
            services.RemoveAll<IDataProtectionProvider>(); services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<PortalDbContext>>(); services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(fixture.ConnectionString));
            if (partial) { services.RemoveAll<IAmoCrmService>(); services.AddScoped<IAmoCrmService>(p => new PartialCrm(new MockAmoCrmService(p.GetRequiredService<IPartnerLeadMatcher>()))); }
        });
    });
    private sealed class PartialCrm(IAmoCrmService inner) : IAmoCrmService
    {
        public Task<IReadOnlyCollection<AmoLeadDto>> GetPartnerLeadsAsync(AmoPartnerReference partner, CancellationToken ct) =>
            partner.Identifier == "18" ? throw new PortalUnavailableException("Temporary CRM failure") : inner.GetPartnerLeadsAsync(partner, ct);
        public Task<AmoLeadDto?> GetPartnerLeadByIdAsync(long id, AmoPartnerReference partner, CancellationToken ct) => inner.GetPartnerLeadByIdAsync(id, partner, ct);
        public Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(CancellationToken ct) => inner.GetStatusesAsync(ct);
    }
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string login)
    {
        var client = Client(factory);
        using var csrf = await client.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { login, password = Password }) };
        request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!);
        using var response = await client.SendAsync(request); Assert.Equal(HttpStatusCode.OK, response.StatusCode); return client;
    }
}
