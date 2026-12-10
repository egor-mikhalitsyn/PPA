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
using PartnerPortal.Application.Partners;
using PartnerPortal.Application.Programs;
using PartnerPortal.Application.Workspace;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class ProgramApiTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Program-test-password-2026!";
    [PostgresFact]
    public async Task AdminConfiguresCompanyAndArbitraryOfferingsWhilePartnerHasReadOnlyCatalog()
    {
        await using var factory = Factory(); using var admin = await Login(factory, "admin"); using var partner = await Login(factory, "vpsville"); using var anonymous = Client(factory);
        var settings = new ProgramSettingsRequest { Name = "Сеть логистики", CompanyName = "Тестовая логистика", Description = "Партнёрская программа складских услуг.", PrimaryColor = "#24533b", WebsiteUrl = "https://example.com", SupportUrl = "https://example.com/contact" };
        using var update = await Write(admin, "/api/admin/program", settings, HttpMethod.Put); Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var publicSettings = (await anonymous.GetFromJsonAsync<ProgramSettingsDto>("/api/public/program"))!;
        Assert.Equal(settings.CompanyName, publicSettings.CompanyName); Assert.Equal(settings.PrimaryColor, publicSettings.PrimaryColor);
        var code = "LOGISTICS-" + Guid.NewGuid().ToString("N");
        var request = new OfferingRequest { Code = code, Name = "Аренда склада", Description = "Хранение товаров и обработка заказов", Audience = "Магазины и производители", Questions = ["Какая нужна площадь?"], IsActive = true };
        using var created = await Write(admin, "/api/admin/program/offerings", request); Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var offering = (await created.Content.ReadFromJsonAsync<OfferingDto>())!;
        Assert.Contains((await partner.GetFromJsonAsync<OfferingDto[]>("/api/program/offerings"))!, o => o.Id == offering.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(partner, "/api/admin/program", settings, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/program/offerings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await partner.GetAsync("/api/admin/program/reward-rules")).StatusCode);
        using var badColor = await Write(admin, "/api/admin/program", new { settings.Name, settings.CompanyName, settings.Description, primaryColor = "#ffffff" }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.BadRequest, badColor.StatusCode);
        using var unsafeUrl = await Write(admin, "/api/admin/program", new { settings.Name, settings.CompanyName, settings.Description, primaryColor = "#24533b", supportUrl = "javascript:alert(1)" }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.BadRequest, unsafeUrl.StatusCode);
        using var archive = await Write(admin, $"/api/admin/program/offerings/{offering.Id}", new OfferingRequest { Code = code, Name = request.Name, Description = request.Description, IsActive = false }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, archive.StatusCode);
        Assert.DoesNotContain((await partner.GetFromJsonAsync<OfferingDto[]>("/api/program/offerings"))!, o => o.Id == offering.Id);
        Assert.Contains((await admin.GetFromJsonAsync<OfferingDto[]>("/api/admin/program/offerings"))!, o => o.Id == offering.Id && !o.IsActive);
        using var changedCode = await Write(admin, $"/api/admin/program/offerings/{offering.Id}", new OfferingRequest { Code = code + "X", Name = request.Name, Description = request.Description }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.Conflict, changedCode.StatusCode);
        await using var db = fixture.CreateContext();
        Assert.Empty(await db.KnowledgeMaterials.ToArrayAsync()); // A new installation has no agency-specific content.
        Assert.Contains(await db.AdminAudits.ToArrayAsync(), a => a.Action == "Program.SettingsUpdated");
    }

    [PostgresFact]
    public async Task RulesDriveConfirmedReceiptsPreserveOldAmountsAndSupportOneTimeFixedRewards()
    {
        var crm = new ReceiptsCrm(); await using var factory = Factory(crm); using var admin = await Login(factory, "admin");
        using var offer = await Write(admin, "/api/admin/program/offerings", new OfferingRequest { Code = "WAREHOUSE", Name = "Склад", Description = "Услуги хранения" });
        Assert.Equal(HttpStatusCode.OK, offer.StatusCode);
        var partner = await CreatePartner(admin);
        var common = new TermsRequest { EffectiveFrom = new(2026, 1, 1), Service = "WAREHOUSE", Percent = 10, Description = "Общее правило" };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, "/api/admin/program/reward-rules", common)).StatusCode);
        var path = $"/api/admin/workspace/{partner.Id}/rewards";
        var first = (await admin.GetFromJsonAsync<FinanceDto>(path))!;
        Assert.Equal(100m, Assert.Single(first.Entries).Amount); Assert.True(Assert.Single(first.Terms).IsDefault);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, "/api/admin/program/reward-rules", common)).StatusCode);
        var next = new TermsRequest { EffectiveFrom = new(2026, 2, 1), Service = "WAREHOUSE", Percent = 20, Description = "Новая ставка" };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, "/api/admin/program/reward-rules", next)).StatusCode);
        crm.IncludeSecond = true;
        var second = (await admin.GetFromJsonAsync<FinanceDto>(path))!;
        Assert.Equal(100m, Assert.Single(second.Entries, e => e.ReceiptId == "r1").Amount);
        Assert.Equal(400m, Assert.Single(second.Entries, e => e.ReceiptId == "r2").Amount);
        var fixedRule = new TermsRequest { EffectiveFrom = new(2026, 3, 1), Service = "WAREHOUSE", Calculation = "Fixed", FixedAmount = 300, Description = "Особые условия партнёра" };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, $"/api/admin/workspace/{partner.Id}/terms", fixedRule)).StatusCode);
        crm.IncludeThird = true;
        var third = (await admin.GetFromJsonAsync<FinanceDto>(path))!;
        var fixedEntry = Assert.Single(third.Entries, e => e.ReceiptId == "r3"); Assert.Equal(300m, fixedEntry.Amount); Assert.Equal("Fixed", fixedEntry.Calculation);
        Assert.Equal(800m, third.Accrued);
        // Repeated sync is idempotent, even after adding a retroactive version.
        Assert.Equal(3, (await admin.GetFromJsonAsync<FinanceDto>(path))!.Entries.Length);
        var oncePartner = await CreatePartner(admin);
        var once = new TermsRequest { EffectiveFrom = new(2026, 1, 1), Service = "WAREHOUSE", Calculation = "Fixed", FixedAmount = 250, Model = "OneTime", Description = "Один раз" };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, $"/api/admin/workspace/{oncePartner.Id}/terms", once)).StatusCode);
        var onceFinance = (await admin.GetFromJsonAsync<FinanceDto>($"/api/admin/workspace/{oncePartner.Id}/rewards"))!;
        Assert.Equal(250m, Assert.Single(onceFinance.Entries).Amount);
        using var invalid = await Write(admin, "/api/admin/program/reward-rules", new TermsRequest { EffectiveFrom = new(2026, 5, 1), Calculation = "Fixed", FixedAmount = 0, Description = "Invalid" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private WebApplicationFactory<Program> Factory(ReceiptsCrm? crm = null) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development");
        var settings = new Dictionary<string, string?> { ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "true", ["DevelopmentSeed:ExampleContent"] = "false", ["DevelopmentSeed:AdminPassword"] = Password, ["DevelopmentSeed:PartnerPassword"] = Password };
        if (crm is not null)
        {
            settings["AmoCrm:UseMock"] = "false"; settings["AmoCrm:BaseUrl"] = "https://program-tests.amocrm.ru";
            settings["AmoCrm:ClientId"] = "test-client"; settings["AmoCrm:ClientSecret"] = "test-only-secret";
            settings["AmoCrm:RedirectUri"] = "https://example.com/callback"; settings["AmoCrm:PartnerFieldId"] = "1"; settings["AmoCrm:PaymentRecordsFieldId"] = "2";
        }
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(settings));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDataProtectionProvider>(); services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<PortalDbContext>>(); services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(fixture.ConnectionString));
            if (crm is not null) { services.RemoveAll<IAmoCrmService>(); services.AddSingleton<IAmoCrmService>(crm); }
        });
    });
    private sealed class ReceiptsCrm : IAmoCrmService
    {
        public bool IncludeSecond { get; set; }
        public bool IncludeThird { get; set; }
        private AmoLeadDto Lead()
        {
            var payments = new List<AmoPaymentDto> { new("r1", 1000, new(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc)) };
            if (IncludeSecond) payments.Add(new("r2", 2000, new(2026, 2, 11, 0, 0, 0, DateTimeKind.Utc)));
            if (IncludeThird) payments.Add(new("r3", 500, new(2026, 3, 11, 0, 0, 0, DateTimeKind.Utc)));
            return new(93001, "Заказчик склада", "WAREHOUSE", 142, 10000, new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), payments.Last().PaidAt, Payments: payments);
        }
        public Task<IReadOnlyCollection<AmoLeadDto>> GetPartnerLeadsAsync(AmoPartnerReference partner, CancellationToken ct) => Task.FromResult<IReadOnlyCollection<AmoLeadDto>>([Lead()]);
        public Task<AmoLeadDto?> GetPartnerLeadByIdAsync(long id, AmoPartnerReference partner, CancellationToken ct) => Task.FromResult<AmoLeadDto?>(id == 93001 ? Lead() : null);
        public Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyCollection<AmoStatusDto>>([]);
    }
    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string login)
    { var client = Client(factory); using var response = await Write(client, "/api/auth/login", new { login, password = Password }); Assert.Equal(HttpStatusCode.OK, response.StatusCode); return client; }
    private static async Task<PartnerAdminDto> CreatePartner(HttpClient client)
    {
        var name = "program-" + Guid.NewGuid().ToString("N");
        using var response = await Write(client, "/api/admin/partners", new { name, login = name, password = Password, amoPartnerIdentifier = name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
    }
    private static async Task<HttpResponseMessage> Write(HttpClient client, string path, object body, HttpMethod? method = null)
    {
        using var csrf = await client.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!); return await client.SendAsync(request);
    }
}
