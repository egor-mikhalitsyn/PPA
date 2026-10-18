namespace PartnerPortal.Domain.Entities;

public sealed class StatusMapping : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int Id { get; set; }
    public long AmoStatusId { get; set; }
    public long AmoPipelineId { get; set; }
    public string PublicName { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }
    public string Category { get; set; } = "Active";
}
