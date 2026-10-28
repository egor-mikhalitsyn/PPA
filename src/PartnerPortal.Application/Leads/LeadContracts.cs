using System.ComponentModel.DataAnnotations;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Application.Leads;

public sealed class LeadQuery : IValidatableObject
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
    [StringLength(200)] public string? Search { get; init; }
    [StringLength(100)] public string? Status { get; init; }
    [StringLength(200)] public string? Service { get; init; }
    [RegularExpression("^(active|won|lost)$")] public string? Category { get; init; }
    [RegularExpression("^(newest|oldest|value)$")] public string Sort { get; init; } = "newest";
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateFrom > DateTo)
            yield return new ValidationResult("Начальная дата должна быть не позже конечной.", [nameof(DateFrom), nameof(DateTo)]);
    }
}

public sealed record PartnerLeadDto(long Id, string CustomerName, string? Service, string Status,
    decimal? Price, DateTime CreatedAt, DateTime UpdatedAt);
public sealed record DashboardDto(string PartnerName, int TotalLeads, int ActiveLeads, int WonDeals,
    IReadOnlyCollection<PartnerLeadDto> RecentLeads, int LostDeals, decimal ConversionRate,
    IReadOnlyCollection<LeadMonthDto> LeadDynamics, DateTime? LastLeadUpdatedAt,
    DateTime? FetchedAt = null, IReadOnlyCollection<LeadStatusCountDto>? StatusCounts = null,
    DateOnly? PeriodFrom = null, DateOnly? PeriodTo = null);
public sealed record LeadStatusCountDto(string Status, int Count, string Category);
public sealed record LeadMonthDto(DateOnly Month, int Leads);
public sealed record LeadFiltersDto(IReadOnlyCollection<string> Statuses, IReadOnlyCollection<string> Services, IReadOnlyCollection<string>? Stages = null);

public sealed class DashboardQuery : IValidatableObject
{
    [RegularExpression("^(all|month|3|6|custom)$")] public string Period { get; init; } = "all";
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Period == "custom" && (DateFrom is null || DateTo is null))
            yield return new("Укажите обе даты периода.", [nameof(DateFrom), nameof(DateTo)]);
        if (DateFrom > DateTo) yield return new("Начальная дата должна быть не позже конечной.", [nameof(DateFrom), nameof(DateTo)]);
        if (DateFrom is { } from && DateTo is { } to && to.DayNumber - from.DayNumber > 3660)
            yield return new("Выберите период не более 10 лет.", [nameof(DateTo)]);
    }
}

// Partner IDs supplied here come from the validated cookie account, or an Admin-only route.
public interface IPartnerLeadService
{
    Task<PagedResult<PartnerLeadDto>> ListAsync(int partnerId, LeadQuery query, CancellationToken cancellationToken);
    Task<PartnerLeadDto> GetAsync(int partnerId, long leadId, CancellationToken cancellationToken);
    Task<DashboardDto> DashboardAsync(int partnerId, CancellationToken cancellationToken);
    Task<DashboardDto> DashboardAsync(int partnerId, DashboardQuery query, CancellationToken cancellationToken);
    Task<LeadFiltersDto> FiltersAsync(int partnerId, CancellationToken cancellationToken);
}
