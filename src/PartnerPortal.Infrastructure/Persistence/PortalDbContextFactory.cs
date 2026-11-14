using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PartnerPortal.Infrastructure.Security;

namespace PartnerPortal.Infrastructure.Persistence;

public sealed class PortalDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=partner_portal;Username=partner_portal";
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(connectionString).Options;
        // Migrations inspect the model without encrypting or reading token values.
        var protector = new DataProtectionSecretProtector(new EphemeralDataProtectionProvider());
        return new PortalDbContext(options, protector, TimeProvider.System);
    }
}
