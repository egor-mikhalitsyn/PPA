namespace PartnerPortal.Domain.Entities;

public sealed class PartnerContact : AuditableEntity
{
    public int PartnerId { get; set; }
    public string Name { get; set; } = "";
    public string? Position { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsArchived { get; set; }
    public int Revision { get; set; }
}

public sealed class PartnerManagerChange : AuditableEntity
{
    public int PartnerId { get; set; }
    public int? PreviousUserId { get; set; }
    public int? NewUserId { get; set; }
    public int ActorUserId { get; set; }
    public string? PreviousLogin { get; set; }
    public string? NewLogin { get; set; }
    public string ActorLogin { get; set; } = "";
}
