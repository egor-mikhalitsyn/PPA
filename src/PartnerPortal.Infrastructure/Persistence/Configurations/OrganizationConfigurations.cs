using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class OrganizationConfigurations : IEntityTypeConfiguration<Organization>, IEntityTypeConfiguration<OrganizationInvitation>, IEntityTypeConfiguration<OrganizationCrmConnection>
{
    public void Configure(EntityTypeBuilder<Organization> b)
    {
        b.HasKey(x => x.Id); b.Property(x => x.Slug).HasMaxLength(48); b.Property(x => x.Name).HasMaxLength(150);
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasData(new Organization { Id = 1, Slug = "default", Name = "Первая компания", CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        b.HasOne<User>().WithMany().HasForeignKey(x => new { x.Id, x.OwnerUserId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Id).ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
    }
    public void Configure(EntityTypeBuilder<OrganizationInvitation> b)
    {
        b.HasOne<Partner>().WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
        b.HasKey(x => x.Id); b.Property(x => x.TokenHash).HasMaxLength(64); b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<OrganizationCrmConnection> b)
    { b.HasKey(x => new { x.OrganizationId, x.Id }); b.Property(x => x.Id).ValueGeneratedNever(); b.Property(x => x.SettingsJson).IsRequired(); }
}
