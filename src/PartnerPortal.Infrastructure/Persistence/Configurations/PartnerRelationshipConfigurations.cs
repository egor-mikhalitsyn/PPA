using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class PartnerRelationshipConfigurations : IEntityTypeConfiguration<PartnerContact>,
    IEntityTypeConfiguration<PartnerManagerChange>
{
    public void Configure(EntityTypeBuilder<PartnerContact> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne<Partner>().WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Position).HasMaxLength(200);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.Email).HasMaxLength(254);
        b.Property(x => x.Revision).IsConcurrencyToken();
        b.HasIndex(x => new { x.PartnerId, x.IsArchived });
    }

    public void Configure(EntityTypeBuilder<PartnerManagerChange> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne<Partner>().WithMany().HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.PreviousUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.NewUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.PreviousLogin).HasMaxLength(100);
        b.Property(x => x.NewLogin).HasMaxLength(100);
        b.Property(x => x.ActorLogin).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.PartnerId, x.Id });
    }
}
