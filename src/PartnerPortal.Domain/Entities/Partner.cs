namespace PartnerPortal.Domain.Entities;

public sealed class Partner : AuditableEntity
{
    public int? ManagerUserId { get; set; }
    public int ManagerRevision { get; set; }
    // Nullable classifications preserve unknown values on existing partner records.
    public string? PartnerType { get; set; }
    public string? Category { get; set; }
    public string? Segment { get; set; }
    public string[] CooperationModels { get; set; } = [];
    public string Name { get; set; } = string.Empty;
    public string AmoPartnerIdentifier { get; set; } = string.Empty;
    public string? AmoTag { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<User> Users { get; set; } = new List<User>();
}
