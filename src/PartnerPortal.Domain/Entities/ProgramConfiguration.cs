namespace PartnerPortal.Domain.Entities;

// Configuration for the company running this beta instance.
public sealed class ProgramSettings : AuditableEntity
{
    public string Name { get; set; } = "Партнёрский портал";
    public string CompanyName { get; set; } = "Компания";
    public string Description { get; set; } = "Приводите клиентов и отслеживайте результаты сотрудничества.";
    public string? WebsiteUrl { get; set; }
    public string? SupportUrl { get; set; }
    public string PrimaryColor { get; set; } = "#1261ff";
}

public sealed class ProgramOffering : AuditableEntity
{
    // Stable value matching the CRM service field and materials. Names may change independently.
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Audience { get; set; } = "";
    public string[] Questions { get; set; } = [];
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
