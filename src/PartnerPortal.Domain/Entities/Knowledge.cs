namespace PartnerPortal.Domain.Entities;

public sealed class KnowledgeCategory : AuditableEntity
{
    public string SeedKey { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

public sealed class KnowledgeMaterial : AuditableEntity
{
    public string SeedKey { get; set; } = Guid.NewGuid().ToString("N");
    public int CategoryId { get; set; }
    public KnowledgeCategory Category { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Kind { get; set; } = "Article";
    public string Service { get; set; } = string.Empty;
    public string Scenario { get; set; } = string.Empty;
    public string[] Tags { get; set; } = [];
    public string? ShortScript { get; set; }
    public string? LongScript { get; set; }
    public string? SourceUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
    public bool IsStartHere { get; set; }
    public int? UpdatedByUserId { get; set; }
}

public sealed class KnowledgeFavorite : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int UserId { get; set; }
    public int MaterialId { get; set; }
}
