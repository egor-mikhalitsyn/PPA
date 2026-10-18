namespace PartnerPortal.Domain.Entities;

public sealed class AdminAudit : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public long Id { get; set; }
    public int? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public int TargetId { get; set; }
    public DateTime OccurredAt { get; set; }
}
