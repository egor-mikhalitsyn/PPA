using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PartnerPortal.Domain.Entities;
using Xunit;

namespace PartnerPortal.Tests;

[Collection("PostgreSQL")]
public sealed class OrganizationMigrationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task UpgradeKeepsLegacyPartnerMoneyTokensAndCompanyUnderDefaultOrganization()
    {
        await using var db = fixture.CreateContext();
        var tokenConverter = db.Model.FindEntityType(typeof(AmoCrmToken))!.FindProperty(nameof(AmoCrmToken.AccessToken))!.GetValueConverter()!;
        var access = (string)tokenConverter.ConvertToProvider("legacy-access")!; var refresh = (string)tokenConverter.ConvertToProvider("legacy-refresh")!;
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261122185939_ProgramConstructor");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Partners" ("Id", "Name", "AmoPartnerIdentifier", "IsActive", "CreatedAt", "UpdatedAt")
            VALUES (17, 'Legacy Partner', '17', true, now(), now());
            INSERT INTO "Users" ("Id", "Login", "PasswordHash", "Role", "IsActive", "SessionVersion", "CreatedAt", "UpdatedAt")
            VALUES (1, 'legacy-admin', 'test-only-legacy-hash', 'Admin', true, 0, now(), now());
            INSERT INTO "ProgramSettings" ("Id", "Name", "CompanyName", "Description", "PrimaryColor", "CreatedAt", "UpdatedAt")
            VALUES (1, 'Legacy Program', 'Legacy Company', 'Legacy description', '#1261ff', now(), now());
            INSERT INTO "RewardTerms" ("Id", "PartnerId", "EffectiveFrom", "Model", "Percent", "Description", "CreatedAt", "UpdatedAt")
            VALUES (1, 17, '2026-01-01', 'Recurring', 10, 'Legacy terms', now(), now());
            INSERT INTO "RewardEntries" ("Id", "PartnerId", "LeadId", "TermsId", "ReceiptId", "CustomerPayment", "CustomerPaidAt", "Percent", "Amount", "Status", "CreatedAt", "UpdatedAt")
            VALUES (1, 17, 17001, 1, 'old-receipt', 1000, '2026-01-02', 10, 100, 'Approved', now(), now());
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"AmoCrmTokens\" (\"Id\", \"AccessToken\", \"RefreshToken\", \"ExpiresAt\", \"UpdatedAt\") VALUES (1, {access}, {refresh}, {DateTime.UtcNow.AddHours(1)}, {DateTime.UtcNow})");
        await migrator.MigrateAsync();
        var company = await db.Organizations.SingleAsync(); Assert.Equal("default", company.Slug); Assert.Equal("Legacy Company", company.Name); Assert.Equal(1, company.OwnerUserId);
        var partner = await db.Partners.SingleAsync(); Assert.Equal(17, partner.Id); Assert.Equal(1, partner.OrganizationId);
        var reward = await db.RewardEntries.SingleAsync(); Assert.Equal(100m, reward.Amount); Assert.Equal("Approved", reward.Status);
        Assert.Equal(10m, (await db.RewardTerms.SingleAsync()).Percent);
        Assert.Equal("legacy-access", (await db.AmoCrmTokens.SingleAsync()).AccessToken);
        Assert.Equal("Legacy Program", (await db.ProgramSettings.SingleAsync()).Name);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
