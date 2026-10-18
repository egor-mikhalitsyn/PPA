namespace PartnerPortal.Domain.Entities;

public interface IOrganizationEntity
{
    int OrganizationId { get; set; }
}

public sealed class Organization
{
    public int Id { get; set; }
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public int? OwnerUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

public sealed class OrganizationInvitation : AuditableEntity
{
    public int? PartnerId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public int CreatedByUserId { get; set; }
}

// Serialized CRM configuration is encrypted by Infrastructure, including the client secret.
public sealed class OrganizationCrmConnection : AuditableEntity
{
    public string SettingsJson { get; set; } = "";
}
