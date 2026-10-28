namespace PartnerPortal.Application.Leads;

public sealed record ChannelPartnerDto(int Id, string Name, bool IsActive, bool Available,
    int? TotalLeads, int? ActiveLeads, int? WonDeals, int? LostDeals, decimal? ConversionRate,
    DateTime? LastLeadUpdatedAt);

public sealed record ChannelDashboardDto(int TotalPartners, int ActivePartners, int LoadedPartners,
    int PartnersWithLeads, int TotalLeads, int ActiveLeads, int WonDeals, int LostDeals,
    decimal ConversionRate, IReadOnlyCollection<ChannelPartnerDto> Partners,
    IReadOnlyCollection<LeadMonthDto> LeadDynamics, IReadOnlyCollection<LeadStatusCountDto> StatusCounts,
    DateTime FetchedAt, DateOnly? PeriodFrom, DateOnly? PeriodTo, bool IsMock);

public interface IChannelDashboardService
{
    Task<ChannelDashboardDto> DashboardAsync(DashboardQuery query, CancellationToken cancellationToken);
}
