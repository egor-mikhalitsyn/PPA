using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class ProgramConfigurations : IEntityTypeConfiguration<ProgramSettings>, IEntityTypeConfiguration<ProgramOffering>
{
    public void Configure(EntityTypeBuilder<ProgramSettings> b)
    {
        b.HasKey(x => new { x.OrganizationId, x.Id }); b.Property(x => x.Id).ValueGeneratedNever();
        b.ToTable("ProgramSettings", t => t.HasCheckConstraint("CK_ProgramSettings_Singleton", "\"Id\" = 1"));
        b.Property(x => x.Name).HasMaxLength(80); b.Property(x => x.CompanyName).HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(1000); b.Property(x => x.PrimaryColor).HasMaxLength(7);
        b.Property(x => x.WebsiteUrl).HasMaxLength(2000); b.Property(x => x.SupportUrl).HasMaxLength(2000);
    }
    public void Configure(EntityTypeBuilder<ProgramOffering> b)
    {
        b.HasKey(x => x.Id); b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Code).HasMaxLength(100); b.Property(x => x.Name).HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(2000); b.Property(x => x.Audience).HasMaxLength(1000);
    }
}
