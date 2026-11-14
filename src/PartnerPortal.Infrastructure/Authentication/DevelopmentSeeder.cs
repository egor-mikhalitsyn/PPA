using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Authentication;

public sealed class DevelopmentSeedOptions
{
    public bool Enabled { get; set; }
    public string AdminPassword { get; set; } = string.Empty;
    public string PartnerPassword { get; set; } = string.Empty;
    public bool ExampleContent { get; set; }
}

public sealed class DevelopmentSeeder(
    PortalDbContext db,
    IUserPasswordService passwords,
    IOptions<DevelopmentSeedOptions> options,
    IHostEnvironment environment,
    ILogger<DevelopmentSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled) return;
        if (!environment.IsDevelopment()) throw new InvalidOperationException("Development seeding is forbidden outside Development.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var partner = await db.Partners.SingleOrDefaultAsync(p => p.AmoPartnerIdentifier == "17", cancellationToken);
        if (partner is null)
        {
            if (await db.Partners.AnyAsync(p => p.Id == 17, cancellationToken))
                throw new InvalidOperationException("Development partner ID 17 is already assigned to another amoCRM identifier.");
            partner = new Partner { Id = 17, Name = "VPSville", AmoPartnerIdentifier = "17", AmoTag = "PARTNER_VPSVILLE" };
            db.Partners.Add(partner);
            await db.SaveChangesAsync(cancellationToken);
            // Explicit development IDs must not collide with subsequent generated IDs.
            await db.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('\"Partners\"', 'Id'), GREATEST(17, (SELECT last_value FROM \"Partners_Id_seq\"), (SELECT COALESCE(MAX(\"Id\"), 0) FROM \"Partners\")), true)",
                cancellationToken);
        }

        await EnsureUserAsync("admin", UserRole.Admin, null, options.Value.AdminPassword, cancellationToken);
        await EnsureUserAsync("vpsville", UserRole.Partner, partner.Id, options.Value.PartnerPassword, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        var organization = await db.Organizations.SingleAsync(o => o.Id == db.CurrentOrganizationId, cancellationToken);
        organization.OwnerUserId ??= await db.Users.Where(u => u.Role == UserRole.Admin).OrderBy(u => u.Id).Select(u => (int?)u.Id).FirstOrDefaultAsync(cancellationToken);
        var publicStatuses = new Dictionary<long, string>
        {
            [1001] = "Новая заявка", [1002] = "Обсуждение", [1003] = "Предложение отправлено",
            [142] = "Успешно", [143] = "Закрыта"
        };
        foreach (var (statusId, publicName) in publicStatuses)
            if (!await db.StatusMappings.AnyAsync(s => s.AmoStatusId == statusId, cancellationToken))
                db.StatusMappings.Add(new StatusMapping { AmoStatusId = statusId, PublicName = publicName, IsVisible = true,
                    Category = statusId == 142 ? "Won" : statusId == 143 ? "Lost" : "Active",
                    SortOrder = statusId == 142 ? 30 : statusId == 143 ? 40 : (int)(statusId - 1001) * 10 });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (options.Value.ExampleContent)
        {
            await PartnerPortal.Infrastructure.Workspace.ClientResourceSeed.ApplyAsync(db, cancellationToken);
            await PartnerPortal.Infrastructure.Knowledge.KnowledgeSeed.ApplyAsync(db, null, cancellationToken);
        }
        logger.LogInformation("Development test accounts initialized; existing passwords and activation states were preserved");
    }

    private async Task EnsureUserAsync(string login, UserRole role, int? partnerId, string password, CancellationToken cancellationToken)
    {
        var existing = await db.Users.SingleOrDefaultAsync(user => user.Login == login, cancellationToken);
        if (existing is not null)
        {
            if (existing.Role != role || existing.PartnerId != partnerId)
                throw new InvalidOperationException("Development seed login is already assigned to a different role or partner.");
            return;
        }
        // Admin API may rename the seeded Partner login. Do not create a second account on restart.
        if (partnerId is not null && await db.Users.AnyAsync(user => user.PartnerId == partnerId, cancellationToken))
            return;
        var user = new User { Login = login, Role = role, PartnerId = partnerId };
        user.PasswordHash = passwords.Hash(user, password);
        db.Users.Add(user);
    }
}
