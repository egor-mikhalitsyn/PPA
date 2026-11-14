using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PartnerPortal.Application.Security;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Application.Organizations;
using System.Linq.Expressions;

namespace PartnerPortal.Infrastructure.Persistence;

public sealed class PortalDbContext(
    DbContextOptions<PortalDbContext> options,
    ISecretProtector secretProtector,
    TimeProvider timeProvider, IOrganizationContext? organization = null) : DbContext(options)
{
    public int CurrentOrganizationId => organization?.Id ?? 1;
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationInvitation> OrganizationInvitations => Set<OrganizationInvitation>();
    public DbSet<OrganizationCrmConnection> OrganizationCrmConnections => Set<OrganizationCrmConnection>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<PartnerContact> PartnerContacts => Set<PartnerContact>();
    public DbSet<PartnerManagerChange> PartnerManagerChanges => Set<PartnerManagerChange>();
    public DbSet<StatusMapping> StatusMappings => Set<StatusMapping>();
    public DbSet<AmoCrmToken> AmoCrmTokens => Set<AmoCrmToken>();
    public DbSet<KnowledgeCategory> KnowledgeCategories => Set<KnowledgeCategory>();
    public DbSet<KnowledgeMaterial> KnowledgeMaterials => Set<KnowledgeMaterial>();
    public DbSet<KnowledgeFavorite> KnowledgeFavorites => Set<KnowledgeFavorite>();
    public DbSet<AdminAudit> AdminAudits => Set<AdminAudit>();
    public DbSet<PartnerManager> PartnerManagers => Set<PartnerManager>();
    public DbSet<PartnerQuestion> PartnerQuestions => Set<PartnerQuestion>();
    public DbSet<RewardTerms> RewardTerms => Set<RewardTerms>();
    public DbSet<RewardEntry> RewardEntries => Set<RewardEntry>();
    public DbSet<LeadObservation> LeadObservations => Set<LeadObservation>();
    public DbSet<LeadHistoryEvent> LeadHistoryEvents => Set<LeadHistoryEvent>();
    public DbSet<PartnerNotification> PartnerNotifications => Set<PartnerNotification>();
    public DbSet<KnowledgeProgress> KnowledgeProgress => Set<KnowledgeProgress>();
    public DbSet<ClientResource> ClientResources => Set<ClientResource>();
    public DbSet<ProgramSettings> ProgramSettings => Set<ProgramSettings>();
    public DbSet<ProgramOffering> ProgramOfferings => Set<ProgramOffering>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PortalDbContext).Assembly);
        var audit = modelBuilder.Entity<AdminAudit>();
        audit.HasKey(x => x.Id);
        audit.Property(x => x.Action).HasMaxLength(100).IsRequired();
        audit.Property(x => x.TargetType).HasMaxLength(50).IsRequired();
        audit.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.SetNull);
        var encrypted = new ValueConverter<string, string>(
            value => secretProtector.Protect(value),
            value => secretProtector.Unprotect(value));
        modelBuilder.Entity<AmoCrmToken>().Property(t => t.AccessToken).HasConversion(encrypted);
        modelBuilder.Entity<AmoCrmToken>().Property(t => t.RefreshToken).HasConversion(encrypted);
        modelBuilder.Entity<OrganizationCrmConnection>().Property(t => t.SettingsJson).HasConversion(encrypted);
        ConfigureOrganizations(modelBuilder);
    }

    private void ConfigureOrganizations(ModelBuilder modelBuilder)
    {
        var types = modelBuilder.Model.GetEntityTypes().Where(t => typeof(IOrganizationEntity).IsAssignableFrom(t.ClrType)).ToArray();
        foreach (var type in types)
        {
            var builder = modelBuilder.Entity(type.ClrType);
            builder.Property<int>(nameof(IOrganizationEntity.OrganizationId)).HasDefaultValue(1).IsConcurrencyToken();
            var parameter = Expression.Parameter(type.ClrType, "record");
            builder.HasQueryFilter(Expression.Lambda(Expression.Equal(Expression.Property(parameter, nameof(IOrganizationEntity.OrganizationId)),
                Expression.Property(Expression.Constant(this), nameof(CurrentOrganizationId))), parameter));
            foreach (var index in type.GetIndexes().Where(i => i.IsUnique && i.Properties.All(p => p.Name != "OrganizationId")).ToArray())
            {
                var names = new[] { "OrganizationId" }.Concat(index.Properties.Select(p => p.Name)).ToArray();
                var filter = index.GetFilter(); type.RemoveIndex(index.Properties);
                builder.HasIndex(names).IsUnique().HasFilter(filter);
            }
        }
        // Composite foreign keys prevent cross-company references even in raw SQL.
        foreach (var type in types)
        foreach (var foreignKey in type.GetForeignKeys().Where(f => typeof(IOrganizationEntity).IsAssignableFrom(f.PrincipalEntityType.ClrType)).ToArray())
        {
            var principal = foreignKey.PrincipalEntityType;
            var principalProperties = new[] { principal.FindProperty("OrganizationId")! }
                .Concat(foreignKey.PrincipalKey.Properties.Where(p => p.Name != "OrganizationId")).ToArray();
            var key = principal.FindKey(principalProperties) ?? principal.AddKey(principalProperties);
            var dependentProperties = new[] { type.FindProperty("OrganizationId")! }
                .Concat(foreignKey.Properties.Where(p => p.Name != "OrganizationId")).ToArray();
            foreignKey.SetProperties(dependentProperties, key);
            // OrganizationId is mandatory. Preserve optional author records by restricting deletion instead of nulling the company.
            if (foreignKey.DeleteBehavior == DeleteBehavior.SetNull) foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
        foreach (var type in types)
            modelBuilder.Entity(type.ClrType).HasOne(typeof(Organization)).WithMany().HasForeignKey("OrganizationId").OnDelete(DeleteBehavior.Restrict);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void SetTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<IOrganizationEntity>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            if (entry.State == EntityState.Added && entry.Entity.OrganizationId == 0) entry.Entity.OrganizationId = CurrentOrganizationId;
            if (entry.Entity.OrganizationId != CurrentOrganizationId || entry.State != EntityState.Added &&
                (entry.Property("OrganizationId").IsModified || (int)entry.Property("OrganizationId").OriginalValue! != CurrentOrganizationId))
                throw new InvalidOperationException("Cross-organization writes are forbidden.");
        }
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
            if (entry.State == EntityState.Modified) entry.Property(x => x.CreatedAt).IsModified = false;
        }
        foreach (var entry in ChangeTracker.Entries<AmoCrmToken>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
    }
}
