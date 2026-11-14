using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint("CK_Users_RolePartner",
                "(\"Role\" = 'Admin' AND \"PartnerId\" IS NULL) OR (\"Role\" = 'Partner' AND \"PartnerId\" IS NOT NULL)");
            table.HasCheckConstraint("CK_Users_NormalizedLogin", "\"Login\" = lower(btrim(\"Login\")) AND length(\"Login\") > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Login).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Login).IsUnique();
        builder.Property(x => x.PasswordHash).HasMaxLength(1024).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.Partner).WithMany(x => x.Users)
            .HasForeignKey(x => x.PartnerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PartnerConfiguration : IEntityTypeConfiguration<Partner>
{
    public void Configure(EntityTypeBuilder<Partner> builder)
    {
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ManagerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.ManagerRevision).IsConcurrencyToken();
        builder.ToTable("Partners", table => table.HasCheckConstraint(
            "CK_Partners_Identifier", "length(btrim(\"AmoPartnerIdentifier\")) > 0 AND \"AmoPartnerIdentifier\" = btrim(\"AmoPartnerIdentifier\")"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PartnerType).HasMaxLength(20);
        builder.Property(x => x.Category).HasMaxLength(20);
        builder.Property(x => x.Segment).HasMaxLength(1);
        builder.Property(x => x.CooperationModels).HasColumnType("text[]");
        builder.ToTable("Partners", t =>
        {
            t.HasCheckConstraint("CK_Partner_Type", "\"PartnerType\" IS NULL OR \"PartnerType\" IN ('Company','Specialist','Referrer')");
            t.HasCheckConstraint("CK_Partner_Category", "\"Category\" IS NULL OR \"Category\" IN ('Regular','Key')");
            t.HasCheckConstraint("CK_Partner_Segment", "\"Segment\" IS NULL OR \"Segment\" IN ('A','B','C','D')");
            t.HasCheckConstraint("CK_Partner_Models", "\"CooperationModels\" <@ ARRAY['Referrals','Products','Resale','Audience']::text[] AND cardinality(\"CooperationModels\") <= 4");
        });
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.AmoPartnerIdentifier).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AmoTag).HasMaxLength(200);
        builder.HasIndex(x => x.AmoPartnerIdentifier).IsUnique();
        builder.HasIndex(x => x.AmoTag).IsUnique().HasFilter("\"AmoTag\" IS NOT NULL");
    }
}

public sealed class StatusMappingConfiguration : IEntityTypeConfiguration<StatusMapping>
{
    public void Configure(EntityTypeBuilder<StatusMapping> builder)
    {
        builder.ToTable("StatusMappings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PublicName).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.AmoPipelineId, x.AmoStatusId }).IsUnique();
        builder.Property(x => x.Category).HasMaxLength(20).IsRequired();
    }
}

public sealed class AmoCrmTokenConfiguration : IEntityTypeConfiguration<AmoCrmToken>
{
    public void Configure(EntityTypeBuilder<AmoCrmToken> builder)
    {
        builder.ToTable("AmoCrmTokens", table => table.HasCheckConstraint("CK_AmoCrmTokens_SingleAccount", "\"Id\" = 1"));
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.AccessToken).IsRequired();
        builder.Property(x => x.RefreshToken).IsRequired();
    }
}
