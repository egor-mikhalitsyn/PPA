using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Persistence.Configurations;

public sealed class WorkspaceConfigurations : IEntityTypeConfiguration<PartnerManager>,
    IEntityTypeConfiguration<PartnerQuestion>, IEntityTypeConfiguration<RewardTerms>,
    IEntityTypeConfiguration<RewardEntry>, IEntityTypeConfiguration<LeadObservation>,
    IEntityTypeConfiguration<LeadHistoryEvent>, IEntityTypeConfiguration<PartnerNotification>,
    IEntityTypeConfiguration<KnowledgeProgress>, IEntityTypeConfiguration<ClientResource>
{
    public void Configure(EntityTypeBuilder<PartnerManager> b)
    { b.HasKey(x => x.Id); b.HasIndex(x => x.PartnerId).IsUnique(); Partner(b); b.Property(x => x.Name).HasMaxLength(200); b.Property(x => x.TelegramUrl).HasMaxLength(500); b.Property(x => x.MaxUrl).HasMaxLength(500); }
    public void Configure(EntityTypeBuilder<PartnerQuestion> b)
    { b.HasKey(x => x.Id); Partner(b); b.HasIndex(x => new { x.PartnerId, x.CreatedAt }); b.Property(x => x.Subject).HasMaxLength(200); b.Property(x => x.Body).HasMaxLength(5000); b.Property(x => x.Answer).HasMaxLength(5000); b.Property(x => x.Status).HasMaxLength(20); }
    public void Configure(EntityTypeBuilder<RewardTerms> b)
    {
        b.HasKey(x => x.Id); Partner(b);
        b.HasIndex(x => new { x.PartnerId, x.Service, x.EffectiveFrom }).IsUnique().HasFilter("\"PartnerId\" IS NOT NULL");
        b.HasIndex(x => new { x.Service, x.EffectiveFrom }).IsUnique().HasFilter("\"PartnerId\" IS NULL");
        b.Property(x => x.Service).HasMaxLength(100).HasDefaultValue("");
        b.Property(x => x.Calculation).HasMaxLength(20).HasDefaultValue("Percent");
        b.Property(x => x.FixedAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        b.Property(x => x.Percent).HasPrecision(5, 2); b.Property(x => x.Model).HasMaxLength(20); b.Property(x => x.Description).HasMaxLength(2000);
        b.ToTable("RewardTerms", t => t.HasCheckConstraint("CK_RewardTerms_Calculation", "(\"Calculation\" = 'Percent' AND \"Percent\" > 0 AND \"Percent\" <= 100 AND \"FixedAmount\" = 0) OR (\"Calculation\" = 'Fixed' AND \"FixedAmount\" > 0 AND \"Percent\" = 0)"));
    }
    public void Configure(EntityTypeBuilder<RewardEntry> b)
    {
        b.HasKey(x => x.Id); Partner(b); b.HasIndex(x => new { x.PartnerId, x.LeadId, x.ReceiptId }).IsUnique();
        b.HasOne<RewardTerms>().WithMany().HasForeignKey(x => x.TermsId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.ReceiptId).HasMaxLength(200); b.Property(x => x.PayoutReference).HasMaxLength(200);
        b.Property(x => x.CustomerPayment).HasPrecision(18, 2); b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Percent).HasPrecision(5, 2); b.Property(x => x.Status).HasMaxLength(20);
        b.Property(x => x.Calculation).HasMaxLength(20).HasDefaultValue("Percent");
    }
    public void Configure(EntityTypeBuilder<LeadObservation> b)
    { b.HasKey(x => new { x.PartnerId, x.LeadId }); Partner(b); }
    public void Configure(EntityTypeBuilder<LeadHistoryEvent> b)
    { b.HasKey(x => x.Id); Partner(b); b.HasIndex(x => new { x.PartnerId, x.LeadId, x.ObservedAt }); b.Property(x => x.Kind).HasMaxLength(30); }
    public void Configure(EntityTypeBuilder<PartnerNotification> b)
    { b.HasKey(x => x.Id); Partner(b); b.HasIndex(x => new { x.PartnerId, x.EventKey }).IsUnique(); b.Property(x => x.EventKey).HasMaxLength(200); b.Property(x => x.Kind).HasMaxLength(30); b.Property(x => x.Title).HasMaxLength(300); }
    public void Configure(EntityTypeBuilder<KnowledgeProgress> b)
    {
        b.HasKey(x => new { x.UserId, x.MaterialId });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<KnowledgeMaterial>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Cascade);
    }
    public void Configure(EntityTypeBuilder<ClientResource> b)
    { b.HasKey(x => x.Id); b.HasIndex(x => x.ShareKey).IsUnique(); b.Property(x => x.ShareKey).HasMaxLength(32); b.Property(x => x.Title).HasMaxLength(200); b.Property(x => x.Summary).HasMaxLength(1000); b.Property(x => x.Body).HasMaxLength(50000); b.Property(x => x.Service).HasMaxLength(100); b.Property(x => x.SourceUrl).HasMaxLength(2000); }
    private static void Partner<T>(EntityTypeBuilder<T> b) where T : class =>
        b.HasOne<Partner>().WithMany().HasForeignKey("PartnerId").OnDelete(DeleteBehavior.Restrict);
}
