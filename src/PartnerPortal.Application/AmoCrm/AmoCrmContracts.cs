namespace PartnerPortal.Application.AmoCrm;

public enum PartnerIdentificationMode { CustomField, Tag }

// Resolved from the local Partner record by backend application services, never from a partner's query string.
public sealed record AmoPartnerReference(string Identifier, string? Tag = null);

// Ownership extracted by an integration adapter. Ambiguous custom-field values fail closed.
public sealed record AmoLeadOwnership(IReadOnlyCollection<string> PartnerIdentifiers, IReadOnlyCollection<string> Tags);

// Integration DTOs are internal to the backend. Public status names must be mapped before returning HTTP responses.
public sealed record AmoLeadDto(
    long Id, string CustomerName, string? Service, long AmoStatusId,
    decimal? Price, DateTime CreatedAt, DateTime UpdatedAt, long AmoPipelineId = 0,
    IReadOnlyCollection<AmoPaymentDto>? Payments = null);

public sealed record AmoPaymentDto(string ReceiptId, decimal Amount, DateTime PaidAt);

public sealed record AmoStatusDto(long Id, string InternalName);

public interface IPartnerLeadMatcher
{
    bool BelongsToPartner(AmoLeadOwnership ownership, AmoPartnerReference partner);
}

public interface IAmoCrmService
{
    Task<IReadOnlyCollection<AmoLeadDto>> GetPartnerLeadsAsync(AmoPartnerReference partner, CancellationToken cancellationToken);
    Task<AmoLeadDto?> GetPartnerLeadByIdAsync(long leadId, AmoPartnerReference partner, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(CancellationToken cancellationToken);
}
