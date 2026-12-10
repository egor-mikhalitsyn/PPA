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
using Npgsql;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Knowledge;
using PartnerPortal.Application.Organizations;
using PartnerPortal.Application.Partners;
using PartnerPortal.Application.Programs;
using PartnerPortal.Application.Workspace;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Organizations;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class OrganizationIsolationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string Password = "Organization-test-2026!";
    [PostgresFact]
    public async Task ContactsPersistWithoutAccountsAndRejectForeignAndStaleWrites()
    {
        await using var factory = Factory();
        var a = await Register(factory); var b = await Register(factory);
        using var owner = await Login(factory, a); using var other = await Login(factory, b);
        var partner = await Partner(owner, "Contacts");
        var otherPartner = await Partner(other, "Other contacts");
        var path = $"/api/admin/partners/{partner.Id}/contacts";
        using var created = await Write(owner, path, new { name = "  Anna  ", position = "Director", phone = "+7 900 000 00 01", email = "anna@example.test" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var contact = (await created.Content.ReadFromJsonAsync<PartnerContactDto>())!;
        Assert.Equal("Anna", contact.Name); Assert.Equal(1, contact.Revision);
        Assert.Single((await owner.GetFromJsonAsync<PartnerMemberDto[]>($"/api/admin/partners/{partner.Id}/members"))!);
        using var second = await Write(owner, path, new { name = "Boris" });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(2, (await owner.GetFromJsonAsync<PartnerContactDto[]>(path))!.Length);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        using var partnerClient = await Login(factory, a, "partner");
        Assert.Equal(HttpStatusCode.Forbidden, (await partnerClient.GetAsync(path)).StatusCode);
        using var anonymous = Client(factory, a);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        using var foreign = await Write(other, $"/api/admin/partners/{otherPartner.Id}/contacts/{contact.Id}",
            new { name = "Attack", revision = contact.Revision }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var invalid = await Write(owner, path, new { name = "Invalid", email = "not-an-email" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var archived = await Write(owner, path + "/" + contact.Id, new { name = "Anna updated", isArchived = true, revision = contact.Revision }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);
        using var stale = await Write(owner, path + "/" + contact.Id, new { name = "Lost update", revision = contact.Revision }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var reader = await Login(factory, a);
        var saved = (await reader.GetFromJsonAsync<PartnerContactDto[]>(path))!.Single(c => c.Id == contact.Id);
        Assert.True(saved.IsArchived); Assert.Equal("Anna updated", saved.Name); Assert.Equal(2, saved.Revision);
        var organizationId = (await owner.GetFromJsonAsync<OrganizationDto>("/api/organizations/current"))!.Id;
        await using var scope = Scope(factory, organizationId);
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        Assert.Equal(2, await db.Users.CountAsync()); // Owner and original representative only.
        Assert.Equal(3, await db.AdminAudits.CountAsync(x => x.TargetType == "PartnerContact"));
        db.PartnerContacts.Add(new PartnerContact { PartnerId = otherPartner.Id, Name = "Cross-organization contact" });
        var foreignKey = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(foreignKey.InnerException).SqlState);
    }

    [PostgresFact]
    public async Task ManagerChangesPreserveHistoryAndRejectInvalidAssigneesAndStaleEditors()
    {
        await using var factory = Factory();
        var a = await Register(factory); var b = await Register(factory);
        using var owner = await Login(factory, a); using var other = await Login(factory, b);
        var partner = await Partner(owner, "Assignments");
        var path = $"/api/admin/partners/{partner.Id}/assignment";
        var candidates = (await owner.GetFromJsonAsync<PartnerMemberDto[]>("/api/admin/partners/manager-candidates"))!;
        var ownerId = Assert.Single(candidates).Id;
        var foreignId = Assert.Single((await other.GetFromJsonAsync<PartnerMemberDto[]>("/api/admin/partners/manager-candidates"))!).Id;
        using var foreign = await Write(owner, path, new { userId = foreignId, revision = 0 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var representative = Assert.Single((await owner.GetFromJsonAsync<PartnerMemberDto[]>($"/api/admin/partners/{partner.Id}/members"))!);
        using var wrongRole = await Write(owner, path, new { userId = representative.Id, revision = 0 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, wrongRole.StatusCode);
        using var assigned = await Write(owner, path, new { userId = ownerId, revision = 0 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        var first = (await assigned.Content.ReadFromJsonAsync<PartnerAssignmentDto>())!;
        Assert.Equal(ownerId, first.UserId); Assert.Equal(1, first.Revision);
        Assert.Equal("owner", Assert.Single(first.History).ActorLogin);
        using var noop = await Write(owner, path, new { userId = ownerId, revision = 1 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, noop.StatusCode);
        Assert.Single((await noop.Content.ReadFromJsonAsync<PartnerAssignmentDto>())!.History);
        using var stale = await Write(owner, path, new { revision = 0 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var staffInvite = await Write(owner, "/api/organizations/invitations", new { });
        var invite = (await staffInvite.Content.ReadFromJsonAsync<CreatedInvitationDto>())!;
        using var guest = Client(factory, a);
        using var accepted = await Write(guest, "/api/organizations/accept-invitation", new { token = invite.Token, login = "manager", password = Password });
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        var manager = (await owner.GetFromJsonAsync<PartnerMemberDto[]>("/api/admin/partners/manager-candidates"))!.Single(c => c.Login == "manager");
        using var transferred = await Write(owner, path, new { userId = manager.Id, revision = 1 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, transferred.StatusCode);
        using var otherRead = await other.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, otherRead.StatusCode);
        using var otherWrite = await Write(other, path, new { userId = foreignId, revision = 2 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, otherWrite.StatusCode);
        using var partnerClient = await Login(factory, a, "partner");
        Assert.Equal(HttpStatusCode.Forbidden, (await partnerClient.GetAsync(path)).StatusCode);
        using var disabled = await Write(owner, $"/api/organizations/members/{manager.Id}/active", new { isActive = false }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, disabled.StatusCode);
        Assert.DoesNotContain((await owner.GetFromJsonAsync<PartnerMemberDto[]>("/api/admin/partners/manager-candidates"))!, c => c.Id == manager.Id);
        using var cleared = await Write(owner, path, new { revision = 2 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        using var inactive = await Write(owner, path, new { userId = manager.Id, revision = 3 }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, inactive.StatusCode);
        using var reader = await Login(factory, a);
        var saved = (await reader.GetFromJsonAsync<PartnerAssignmentDto>(path))!;
        Assert.Null(saved.UserId); Assert.Equal(3, saved.Revision); Assert.Equal(3, saved.History.Length);
        var transfer = saved.History[1];
        Assert.Equal(ownerId, transfer.PreviousUserId); Assert.Equal(manager.Id, transfer.NewUserId);
        Assert.Equal("owner", transfer.PreviousLogin); Assert.Equal("manager", transfer.NewLogin);
        Assert.Equal(ownerId, transfer.ActorUserId); Assert.True(transfer.OccurredAt > DateTime.UtcNow.AddMinutes(-5));
        var organizationId = (await owner.GetFromJsonAsync<OrganizationDto>("/api/organizations/current"))!.Id;
        await using var scope = Scope(factory, organizationId);
        var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        var row = await db.Partners.SingleAsync(p => p.Id == partner.Id);
        row.ManagerUserId = foreignId;
        var foreignKey = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(foreignKey.InnerException).SqlState);
    }
    [PostgresFact]
    public async Task PartnerInvitationsGrantOnlyPartnerAccessAndRevokeOneRepresentative()
    {
        await using var factory = Factory();
        var a = await Register(factory); var b = await Register(factory);
        using var owner = await Login(factory, a);
        using var other = await Login(factory, b);
        var partner = await Partner(owner, "Representatives");
        using var created = await Write(owner, $"/api/admin/partners/{partner.Id}/invitations", new { });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var invitation = (await created.Content.ReadFromJsonAsync<CreatedInvitationDto>())!;
        var body = new { token = invitation.Token, login = "representative", password = Password, role = "Admin" };
        using var wrong = Client(factory, b);
        using var wrongResponse = await Write(wrong, "/api/organizations/accept-invitation", body);
        Assert.Equal(HttpStatusCode.NotFound, wrongResponse.StatusCode);
        using var guest = Client(factory, a);
        using var accepted = await Write(guest, "/api/organizations/accept-invitation", body);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        using var repeated = await Write(guest, "/api/organizations/accept-invitation", body);
        Assert.Equal(HttpStatusCode.NotFound, repeated.StatusCode);
        using var first = await Login(factory, a, "partner");
        using var second = await Login(factory, a, "representative");
        Assert.Equal(HttpStatusCode.Forbidden, (await second.GetAsync("/api/admin/partners")).StatusCode);
        var members = (await owner.GetFromJsonAsync<PartnerMemberDto[]>($"/api/admin/partners/{partner.Id}/members"))!;
        Assert.Equal(2, members.Length);
        var representative = members.Single(m => m.Login == "representative");
        using var foreign = await Write(other, $"/api/admin/partners/{partner.Id}/members/{representative.Id}/active", new { isActive = false }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var revoked = await Write(owner, $"/api/admin/partners/{partner.Id}/members/{representative.Id}/active", new { isActive = false }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/api/auth/me")).StatusCode);
        // Legacy profile update must continue to work after another representative joins.
        using var edited = await Write(owner, $"/api/admin/partners/{partner.Id}", new { name = "Updated", login = "partner", amoPartnerIdentifier = "17", amoTag = "SHARED_TAG", partnerType = "Company", category = "Key", segment = "B", cooperationModels = new[] { "Referrals", "Audience" } }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var saved = (await owner.GetFromJsonAsync<PartnerAdminDto>($"/api/admin/partners/{partner.Id}"))!;
        Assert.Equal("Company", saved.PartnerType);
        Assert.Equal("Key", saved.Category);
        Assert.Equal("B", saved.Segment);
        Assert.Equal(new[] { "Referrals", "Audience" }, saved.CooperationModels);
    }
    [PostgresFact]
    public async Task RegistrationUsesAFreshScopeAndCreatesAnOwnerAtomically()
    {
        await using var factory = Factory(); using var client = Client(factory);
        await using var scope = Scope(factory, 1);
        var service = scope.ServiceProvider.GetRequiredService<IOrganizationService>();
        var slug = "direct-" + Guid.NewGuid().ToString("N");
        var result = await service.RegisterAsync(new() { CompanyName = "Direct Company", Slug = slug, Login = "owner", Password = Password }, default);
        Assert.Equal(slug, result.Slug);
        await using var db = fixture.CreateContext(); var organization = await db.Organizations.SingleAsync(o => o.Slug == slug);
        Assert.NotNull(organization.OwnerUserId);
    }
    [PostgresFact]
    public async Task SameLoginsAndCrmIdentifiersAreIndependentAndForeignIdsAreRejected()
    {
        await using var factory = Factory(); var a = await Register(factory); var b = await Register(factory);
        using var adminA = await Login(factory, a); using var adminB = await Login(factory, b);
        var partnerA = await Partner(adminA, "Partner A"); var partnerB = await Partner(adminB, "Partner B");
        var partnersA = (await adminA.GetFromJsonAsync<PagedResult<PartnerAdminDto>>("/api/admin/partners"))!;
        Assert.Equal(partnerA.Id, Assert.Single(partnersA.Items).Id);
        Assert.Equal(partnerB.Id, Assert.Single((await adminB.GetFromJsonAsync<PagedResult<PartnerAdminDto>>("/api/admin/partners"))!.Items).Id);
        foreach (var path in new[] { $"/api/admin/partners/{partnerB.Id}", $"/api/admin/partners/{partnerB.Id}/leads", $"/api/admin/workspace/{partnerB.Id}/rewards", $"/api/admin/workspace/{partnerB.Id}/manager" })
            Assert.Equal(HttpStatusCode.NotFound, (await adminA.GetAsync(path)).StatusCode);
        // A supplied partnerId cannot widen a partner's scope.
        using var partnerClientA = await Login(factory, a, "partner");
        Assert.Equal(HttpStatusCode.Forbidden, (await partnerClientA.GetAsync("/api/admin/dashboard")).StatusCode);
        var categoryResponse = await Write(adminA, "/api/admin/knowledge/categories", new { name = "Private A", description = "A", sortOrder = 0, isPublished = true });
        var category = (await categoryResponse.Content.ReadFromJsonAsync<KnowledgeCategoryDto>())!;
        using var materialResponse = await Write(adminA, "/api/admin/knowledge", new { categoryId = category.Id, title = "Only A", summary = "A", body = "Company A content", kind = "Article", isPublished = true });
        var material = (await materialResponse.Content.ReadFromJsonAsync<KnowledgeMaterialDto>())!;
        Assert.Equal(HttpStatusCode.NotFound, (await adminB.GetAsync($"/api/admin/knowledge/{material.Id}")).StatusCode);
        using var stolenCategory = await Write(adminB, "/api/admin/knowledge", new { categoryId = category.Id, title = "Attack", summary = "X", body = "X", kind = "Article" });
        Assert.Equal(HttpStatusCode.NotFound, stolenCategory.StatusCode);
        using var offerResponse = await Write(adminA, "/api/admin/program/offerings", new OfferingRequest { Code = "SHARED", Name = "Offer A", Description = "Only A" });
        var offer = (await offerResponse.Content.ReadFromJsonAsync<OfferingDto>())!;
        using var offerB = await Write(adminB, "/api/admin/program/offerings", new OfferingRequest { Code = "SHARED", Name = "Offer B", Description = "Only B" });
        Assert.Equal(HttpStatusCode.OK, offerB.StatusCode);
        using var updateOtherOffer = await Write(adminB, $"/api/admin/program/offerings/{offer.Id}", new OfferingRequest { Code = "SHARED", Name = "Changed", Description = "Attack" }, HttpMethod.Put);
        Assert.Contains(updateOtherOffer.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.Conflict });
        using var resourceResponse = await Write(adminA, "/api/admin/workspace/resources", new ResourceRequest { Title = "Client A", Summary = "Summary", Body = "Public A", IsPublished = true });
        var resource = (await resourceResponse.Content.ReadFromJsonAsync<ResourceDto>())!;
        using var publicA = Client(factory, a); using var publicB = Client(factory, b);
        Assert.Equal(HttpStatusCode.OK, (await publicA.GetAsync($"/api/public/materials/{resource.ShareKey}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await publicB.GetAsync($"/api/public/materials/{resource.ShareKey}")).StatusCode);
        // Reusing a valid cookie with a different company header neither grants access nor clears the original session.
        adminA.DefaultRequestHeaders.Remove("X-Organization-Slug"); adminA.DefaultRequestHeaders.Add("X-Organization-Slug", b);
        var mismatch = await adminA.GetAsync("/api/admin/partners"); Assert.Equal(HttpStatusCode.Unauthorized, mismatch.StatusCode); Assert.False(mismatch.Headers.Contains("Set-Cookie"));
        adminA.DefaultRequestHeaders.Remove("X-Organization-Slug"); adminA.DefaultRequestHeaders.Add("X-Organization-Slug", a);
        Assert.Equal(HttpStatusCode.OK, (await adminA.GetAsync("/api/auth/me")).StatusCode);
    }

    [PostgresFact]
    public async Task InvitationsAreScopedSingleUseAndOnlyOwnerManagesStaff()
    {
        await using var factory = Factory(); var a = await Register(factory); var b = await Register(factory);
        using var owner = await Login(factory, a); using var otherOwner = await Login(factory, b);
        using var created = await Write(owner, "/api/organizations/invitations", new { });
        var invite = (await created.Content.ReadFromJsonAsync<CreatedInvitationDto>())!;
        using var wrongCompany = Client(factory, b);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(wrongCompany, "/api/organizations/accept-invitation", new { invite.Token, login = "employee", password = Password })).StatusCode);
        using var anonymous = Client(factory, a);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(anonymous, "/api/organizations/accept-invitation", new { invite.Token, login = "employee", password = Password })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(anonymous, "/api/organizations/accept-invitation", new { invite.Token, login = "employee2", password = Password })).StatusCode);
        using var member = await Login(factory, a, "employee");
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(member, "/api/organizations/invitations", new { })).StatusCode);
        var members = (await owner.GetFromJsonAsync<OrganizationMemberDto[]>("/api/organizations/members"))!;
        var employee = Assert.Single(members, m => m.Login == "employee"); var ownerAccount = Assert.Single(members, m => m.IsOwner);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(otherOwner, $"/api/organizations/members/{employee.Id}/active", new { isActive = false }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(owner, $"/api/organizations/members/{ownerAccount.Id}/active", new { isActive = false }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(owner, $"/api/organizations/members/{employee.Id}/active", new { isActive = false }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await member.GetAsync("/api/auth/me")).StatusCode);
    }

    [PostgresFact]
    public async Task CrmSecretsTokensBrandingAndDefaultRulesBelongToOneCompany()
    {
        await using var factory = Factory(); var a = await Register(factory); var b = await Register(factory);
        using var adminA = await Login(factory, a); using var adminB = await Login(factory, b);
        var config = new AmoConfigurationRequest { UseMock = false, BaseUrl = "https://isolation-a.amocrm.ru", ClientId = "client-a", ClientSecret = "secret-only-company-a",
            RedirectUri = "https://example.com/callback", PartnerFieldId = 123 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(adminA, "/api/admin/integration/configuration", config, HttpMethod.Put)).StatusCode);
        var aJson = await adminA.GetStringAsync("/api/admin/integration/configuration"); Assert.DoesNotContain(config.ClientSecret, aJson);
        var bConfig = (await adminB.GetFromJsonAsync<AmoConfigurationDto>("/api/admin/integration/configuration"))!;
        Assert.True(bConfig.UseMock); Assert.False(bConfig.HasClientSecret); Assert.Equal("", bConfig.BaseUrl);
        await using var db = fixture.CreateContext(); var orgA = await db.Organizations.SingleAsync(o => o.Slug == a); var orgB = await db.Organizations.SingleAsync(o => o.Slug == b);
        await using var scopeA = Scope(factory, orgA.Id); await using var scopeB = Scope(factory, orgB.Id);
        var dbA = scopeA.ServiceProvider.GetRequiredService<PortalDbContext>(); var dbB = scopeB.ServiceProvider.GetRequiredService<PortalDbContext>();
        dbA.AmoCrmTokens.Add(new() { Id = 1, AccessToken = "access-a", RefreshToken = "refresh-a", ExpiresAt = DateTime.UtcNow.AddHours(1) });
        dbB.AmoCrmTokens.Add(new() { Id = 1, AccessToken = "access-b", RefreshToken = "refresh-b", ExpiresAt = DateTime.UtcNow.AddHours(1) });
        await dbA.SaveChangesAsync(); await dbB.SaveChangesAsync();
        Assert.Equal("access-a", (await dbA.AmoCrmTokens.SingleAsync()).AccessToken); Assert.Equal("access-b", (await dbB.AmoCrmTokens.SingleAsync()).AccessToken);
        await using var connection = new NpgsqlConnection(fixture.ConnectionString); await connection.OpenAsync();
        await using var sql = new NpgsqlCommand("SELECT \"SettingsJson\" FROM \"OrganizationCrmConnections\" WHERE \"OrganizationId\" = @id", connection); sql.Parameters.AddWithValue("id", orgA.Id);
        Assert.DoesNotContain(config.ClientSecret, (string)(await sql.ExecuteScalarAsync())!);
        Assert.Equal(HttpStatusCode.OK, (await Write(adminA, "/api/admin/program", new ProgramSettingsRequest { Name = "Program A", CompanyName = "Company A", Description = "A", PrimaryColor = "#24533b" }, HttpMethod.Put)).StatusCode);
        using var publicB = Client(factory, b); Assert.NotEqual("Company A", (await publicB.GetFromJsonAsync<ProgramSettingsDto>("/api/public/program"))!.CompanyName);
        Assert.Equal(HttpStatusCode.OK, (await Write(adminA, "/api/admin/program/reward-rules", new TermsRequest { EffectiveFrom = new(2026, 1, 1), Percent = 10, Description = "A only" })).StatusCode);
        Assert.Empty((await adminB.GetFromJsonAsync<TermsDto[]>("/api/admin/program/reward-rules"))!);
    }

    [PostgresFact]
    public async Task DatabaseAndContextRejectCrossCompanyRelationshipsAndUpdates()
    {
        await using var factory = Factory(); var a = await Register(factory); var b = await Register(factory);
        using var adminA = await Login(factory, a); var partnerA = await Partner(adminA, "A");
        await using var catalog = fixture.CreateContext(); var orgA = await catalog.Organizations.SingleAsync(o => o.Slug == a); var orgB = await catalog.Organizations.SingleAsync(o => o.Slug == b);
        await using (var scopeB = Scope(factory, orgB.Id))
        {
            var db = scopeB.ServiceProvider.GetRequiredService<PortalDbContext>();
            db.Users.Add(new() { Login = "forged", PasswordHash = "test-hash", Role = UserRole.Partner, PartnerId = partnerA.Id });
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }
        await using (var scopeB = Scope(factory, orgB.Id))
        {
            var db = scopeB.ServiceProvider.GetRequiredService<PortalDbContext>();
            db.Partners.Attach(new() { Id = partnerA.Id, OrganizationId = orgB.Id, Name = "Forged", AmoPartnerIdentifier = "17" }).Property(p => p.Name).IsModified = true;
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }
        await using (var scopeA = Scope(factory, orgA.Id))
        {
            var db = scopeA.ServiceProvider.GetRequiredService<PortalDbContext>(); var partner = await db.Partners.SingleAsync(p => p.Id == partnerA.Id);
            Assert.Equal("A", partner.Name);
            Assert.All(db.Model.GetEntityTypes().Where(t => typeof(IOrganizationEntity).IsAssignableFrom(t.ClrType)), t => Assert.NotNull(t.GetQueryFilter()));
        }
    }

    private static Microsoft.Extensions.DependencyInjection.AsyncServiceScope Scope(WebApplicationFactory<Program> factory, int id)
    { var scope = factory.Services.CreateAsyncScope(); scope.ServiceProvider.GetRequiredService<OrganizationContext>().Select(id); return scope; }
    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseEnvironment("Development"); builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        { ["Portal:ApplyMigrationsOnStartup"] = "false", ["DevelopmentSeed:Enabled"] = "false", ["AmoCrm:UseMock"] = "true" }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDataProtectionProvider>(); services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            services.RemoveAll<DbContextOptions<PortalDbContext>>(); services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(fixture.ConnectionString));
        });
    });
    private static HttpClient Client(WebApplicationFactory<Program> factory, string slug = "default")
    { var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false }); client.DefaultRequestHeaders.Add("X-Organization-Slug", slug); return client; }
    private static async Task<string> Register(WebApplicationFactory<Program> factory)
    {
        using var client = Client(factory); var slug = "org-" + Guid.NewGuid().ToString("N");
        using var response = await Write(client, "/api/organizations/register", new { companyName = slug, slug, login = "owner", password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); return (await response.Content.ReadFromJsonAsync<RegisteredOrganizationDto>())!.Slug;
    }
    private static async Task<HttpClient> Login(WebApplicationFactory<Program> factory, string slug, string login = "owner")
    { var client = Client(factory, slug); using var response = await Write(client, "/api/auth/login", new { login, password = Password }); Assert.Equal(HttpStatusCode.OK, response.StatusCode); return client; }
    private static async Task<PartnerAdminDto> Partner(HttpClient client, string name)
    {
        using var response = await Write(client, "/api/admin/partners", new { name, login = "partner", password = Password, amoPartnerIdentifier = "17", amoTag = "SHARED_TAG" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return (await response.Content.ReadFromJsonAsync<PartnerAdminDto>())!;
    }
    private static async Task<HttpResponseMessage> Write(HttpClient client, string path, object body, HttpMethod? method = null)
    {
        using var csrf = await client.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) }; request.Headers.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("token").GetString()!);
        return await client.SendAsync(request);
    }
}
