namespace PartnerPortal.Domain.Entities;

public abstract class AuditableEntity : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
