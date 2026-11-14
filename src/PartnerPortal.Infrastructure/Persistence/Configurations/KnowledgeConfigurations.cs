using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class KnowledgeCategoryConfiguration : IEntityTypeConfiguration<KnowledgeCategory>
{
    public void Configure(EntityTypeBuilder<KnowledgeCategory> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.SeedKey).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.SeedKey).IsUnique();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
    }
}
public sealed class KnowledgeMaterialConfiguration : IEntityTypeConfiguration<KnowledgeMaterial>
{
    public void Configure(EntityTypeBuilder<KnowledgeMaterial> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.SeedKey).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.SeedKey).IsUnique();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Summary).HasMaxLength(1000).IsRequired();
        b.Property(x => x.Kind).HasMaxLength(20).IsRequired();
        b.Property(x => x.Service).HasMaxLength(100);
        b.Property(x => x.Scenario).HasMaxLength(200);
        b.Property(x => x.SourceUrl).HasMaxLength(2000);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
public sealed class KnowledgeFavoriteConfiguration : IEntityTypeConfiguration<KnowledgeFavorite>
{
    public void Configure(EntityTypeBuilder<KnowledgeFavorite> b)
    {
        b.HasKey(x => new { x.UserId, x.MaterialId });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<KnowledgeMaterial>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Cascade);
    }
}
