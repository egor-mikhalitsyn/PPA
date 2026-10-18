namespace PartnerPortal.Domain.Entities;

public sealed class PartnerManager : AuditableEntity
{
    public int PartnerId { get; set; }
    public string Name { get; set; } = "";
    public string? TelegramUrl { get; set; }
    public string? MaxUrl { get; set; }
}

public sealed class PartnerQuestion : AuditableEntity
{
    public int PartnerId { get; set; }
    public long? LeadId { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public string? Answer { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime? AnsweredAt { get; set; }
}

public sealed class RewardTerms : AuditableEntity
{
    public int? PartnerId { get; set; }
    public string Service { get; set; } = "";
    public string Calculation { get; set; } = "Percent";
    public decimal FixedAmount { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public string Model { get; set; } = "Recurring";
    public decimal Percent { get; set; }
    public string Description { get; set; } = "";
}

// Amounts are captured from confirmed CRM receipts and the applicable terms, never from a won stage.
public sealed class RewardEntry : AuditableEntity
{
    public int PartnerId { get; set; }
    public long LeadId { get; set; }
    public int TermsId { get; set; }
    public string ReceiptId { get; set; } = "";
    public decimal CustomerPayment { get; set; }
    public DateTime CustomerPaidAt { get; set; }
    public decimal Percent { get; set; }
    public string Calculation { get; set; } = "Percent";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Accrued";
    public DateTime? ApprovedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PayoutReference { get; set; }
}

public sealed class LeadObservation : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int PartnerId { get; set; }
    public long LeadId { get; set; }
    public long PipelineId { get; set; }
    public long StatusId { get; set; }
    public DateTime ObservedAt { get; set; }
    public DateTime SourceUpdatedAt { get; set; }
}

public sealed class LeadHistoryEvent : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public long Id { get; set; }
    public int PartnerId { get; set; }
    public long LeadId { get; set; }
    public long PipelineId { get; set; }
    public long StatusId { get; set; }
    public string Kind { get; set; } = "Observed";
    public DateTime ObservedAt { get; set; }
    public DateTime SourceUpdatedAt { get; set; }
}

public sealed class PartnerNotification : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public long Id { get; set; }
    public int PartnerId { get; set; }
    public string EventKey { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public long? LeadId { get; set; }
    public int? MaterialId { get; set; }
    public long? HistoryEventId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public sealed class KnowledgeProgress : IOrganizationEntity
{
    public int OrganizationId { get; set; }
    public int UserId { get; set; }
    public int MaterialId { get; set; }
    public DateTime MaterialUpdatedAt { get; set; }
    public DateTime ReadAt { get; set; }
}

public sealed class ClientResource : AuditableEntity
{
    public string ShareKey { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Body { get; set; } = "";
    public string Service { get; set; } = "";
    public string? SourceUrl { get; set; }
    public bool IsPublished { get; set; }
}
