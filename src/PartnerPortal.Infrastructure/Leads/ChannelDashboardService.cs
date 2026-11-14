using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Leads;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.AmoCrm;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Leads;

public sealed class ChannelDashboardService(PortalDbContext db, IAmoCrmService amoCrm,
    TimeProvider clock, OrganizationAmoOptions options) : IChannelDashboardService
{
    public async Task<ChannelDashboardDto> DashboardAsync(DashboardQuery query, CancellationToken cancellationToken)
    {
        var startedAt = clock.GetUtcNow();
        var currentMonth = new DateOnly(startedAt.Year, startedAt.Month, 1);
        DateOnly? from = query.Period switch { "month" => currentMonth, "3" => currentMonth.AddMonths(-2),
            "6" => currentMonth.AddMonths(-5), "custom" => query.DateFrom, _ => null };
        DateOnly? to = query.Period == "all" ? null : query.Period == "custom" ? query.DateTo : DateOnly.FromDateTime(startedAt.UtcDateTime);
        var partners = await db.Partners.AsNoTracking().OrderBy(p => p.Name).ToArrayAsync(cancellationToken);
        var mappings = (await db.StatusMappings.AsNoTracking().ToArrayAsync(cancellationToken))
            .ToDictionary(s => (s.AmoPipelineId, s.AmoStatusId));
        StatusMapping? Mapping(AmoLeadDto lead) => mappings.GetValueOrDefault((lead.AmoPipelineId, lead.AmoStatusId))
            ?? mappings.GetValueOrDefault((0, lead.AmoStatusId));
        string Category(AmoLeadDto lead) => Mapping(lead)?.Category ?? (lead.AmoStatusId == 142 ? "Won" : lead.AmoStatusId == 143 ? "Lost" : "Active");

        var rows = new List<ChannelPartnerDto>();
        var allLeads = new List<AmoLeadDto>();
        // One scoped DbContext is also used by OAuth refresh. Fetch partners sequentially.
        foreach (var partner in partners)
        {
            try
            {
                var source = await amoCrm.GetPartnerLeadsAsync(new(partner.AmoPartnerIdentifier, partner.AmoTag), cancellationToken);
                var cohort = source.Where(l => Mapping(l)?.IsVisible != false)
                    .Where(l => (from is null || DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) >= from)
                        && (to is null || DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) <= to)).ToArray();
                var won = cohort.Count(l => Category(l) == "Won");
                rows.Add(new(partner.Id, partner.Name, partner.IsActive, true, cohort.Length,
                    cohort.Count(l => Category(l) == "Active"), won, cohort.Count(l => Category(l) == "Lost"),
                    Rate(won, cohort.Length), cohort.Select(l => (DateTime?)l.UpdatedAt).Max()));
                allLeads.AddRange(cohort);
            }
            catch (Exception e) when (e is PortalUnavailableException or HttpRequestException || e is TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // Unavailable data must never look like a partner with zero sales.
                rows.Add(new(partner.Id, partner.Name, partner.IsActive, false, null, null, null, null, null, null));
            }
        }

        var firstMonth = from is { } start ? new DateOnly(start.Year, start.Month, 1) : currentMonth.AddMonths(-5);
        var lastMonth = to is { } end ? new DateOnly(end.Year, end.Month, 1) : currentMonth;
        if (query.Period == "all" && allLeads.Count > 0)
        {
            var earliest = DateOnly.FromDateTime(allLeads.Min(l => l.CreatedAt.ToUniversalTime()));
            var earliestMonth = new DateOnly(earliest.Year, earliest.Month, 1);
            if (earliestMonth < firstMonth) firstMonth = earliestMonth;
            if (firstMonth < currentMonth.AddMonths(-119)) firstMonth = currentMonth.AddMonths(-119);
        }
        var monthCount = (lastMonth.Year - firstMonth.Year) * 12 + lastMonth.Month - firstMonth.Month + 1;
        var monthCounts = allLeads.GroupBy(l => new DateOnly(l.CreatedAt.Year, l.CreatedAt.Month, 1)).ToDictionary(g => g.Key, g => g.Count());
        var months = Enumerable.Range(0, Math.Max(1, monthCount)).Select(i => firstMonth.AddMonths(i))
            .Select(month => new LeadMonthDto(month, monthCounts.GetValueOrDefault(month))).ToArray();
        var statusCounts = allLeads.GroupBy(l => new { Status = Mapping(l)?.PublicName ?? "В обработке", Category = Category(l) })
            .Select(g => new LeadStatusCountDto(g.Key.Status, g.Count(), g.Key.Category)).OrderBy(s => s.Category).ThenBy(s => s.Status).ToArray();
        var totalWon = rows.Sum(r => r.WonDeals ?? 0);
        return new(partners.Length, partners.Count(p => p.IsActive), rows.Count(r => r.Available), rows.Count(r => r.TotalLeads > 0),
            allLeads.Count, rows.Sum(r => r.ActiveLeads ?? 0), totalWon, rows.Sum(r => r.LostDeals ?? 0), Rate(totalWon, allLeads.Count),
            rows.OrderByDescending(r => r.Available).ThenByDescending(r => r.WonDeals).ThenByDescending(r => r.TotalLeads).ThenBy(r => r.Name).ToArray(),
            months, statusCounts, clock.GetUtcNow().UtcDateTime, from, to, options.Value.UseMock);
    }

    private static decimal Rate(int won, int total) => total == 0 ? 0 : Math.Round(won * 100m / total, 1);
}
