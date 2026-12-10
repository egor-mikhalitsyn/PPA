using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;
using PartnerPortal.Infrastructure.Security;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PARTNER_PORTAL_TEST_POSTGRES")))
            Skip = "Set PARTNER_PORTAL_TEST_POSTGRES to run tests against a temporary PostgreSQL database.";
    }
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"partner_portal_test_{Guid.NewGuid():N}";
    private readonly DataProtectionSecretProtector _protector = new(new EphemeralDataProtectionProvider());
    private string? _adminConnection;
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        _adminConnection = Environment.GetEnvironmentVariable("PARTNER_PORTAL_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(_adminConnection)) return;
        await using var connection = new NpgsqlConnection(_adminConnection);
        await connection.OpenAsync();
        // Only a generated identifier is interpolated. No user-provided database is modified.
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_databaseName}\"", connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync();
        var builder = new NpgsqlConnectionStringBuilder(_adminConnection) { Database = _databaseName };
        ConnectionString = builder.ConnectionString;
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public PortalDbContext CreateContext() => new(
        new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(ConnectionString).Options,
        _protector, TimeProvider.System);

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminConnection)) return;
        // Clear only this fixture's pool; other test databases may still be in use.
        using var poolConnection = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(poolConnection);
        await using var connection = new NpgsqlConnection(_adminConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)", connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition("PostgreSQL", DisableParallelization = true)]
public sealed class PostgresCollection;

[Collection("PostgreSQL")]
public sealed class PostgresFoundationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task MigrationCreatesSchemaAndCanBeAppliedAgain()
    {
        await using var db = fixture.CreateContext();
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.True(await db.Database.CanConnectAsync());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [PostgresFact]
    public async Task PartnerIdentifierMustBeUnique()
    {
        await using var db = fixture.CreateContext();
        db.Partners.Add(new Partner { Name = "First", AmoPartnerIdentifier = "unique-test" });
        await db.SaveChangesAsync();
        db.Partners.Add(new Partner { Name = "Second", AmoPartnerIdentifier = "unique-test" });
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [PostgresFact]
    public async Task PartnerUserMustHavePartnerAssociation()
    {
        await using var db = fixture.CreateContext();
        db.Users.Add(new User { Login = "orphan", PasswordHash = "test-hash", Role = UserRole.Partner });
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.CheckViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    [PostgresFact]
    public async Task AdminCanHaveNoPartnerAndReceivesUtcTimestamps()
    {
        await using var db = fixture.CreateContext();
        var user = new User { Login = "admin-test", PasswordHash = "test-hash", Role = UserRole.Admin };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        Assert.Null(user.PartnerId);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
        Assert.Equal(user.CreatedAt, user.UpdatedAt);

        // PostgreSQL stores microsecond precision; compare the persisted timestamp.
        await db.Entry(user).ReloadAsync();
        var createdAt = user.CreatedAt;
        user.IsActive = false;
        user.CreatedAt = DateTime.UtcNow.AddYears(-1);
        await db.SaveChangesAsync();
        await db.Entry(user).ReloadAsync();
        Assert.Equal(createdAt, user.CreatedAt);
        Assert.True(user.UpdatedAt >= createdAt);
    }

    [PostgresFact]
    public async Task TokensAreEncryptedInPostgresAndRecoveredByEf()
    {
        await using var db = fixture.CreateContext();
        db.AmoCrmTokens.Add(new AmoCrmToken
        {
            Id = 1, AccessToken = "test-access-token", RefreshToken = "test-refresh-token",
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT \"AccessToken\", \"RefreshToken\" FROM \"AmoCrmTokens\" WHERE \"Id\" = 1", connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.DoesNotContain("test-access-token", reader.GetString(0));
        Assert.DoesNotContain("test-refresh-token", reader.GetString(1));

        var token = await db.AmoCrmTokens.SingleAsync();
        Assert.Equal("test-access-token", token.AccessToken);
        Assert.Equal("test-refresh-token", token.RefreshToken);
    }
}
