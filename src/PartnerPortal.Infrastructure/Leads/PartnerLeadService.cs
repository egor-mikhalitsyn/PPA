using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Leads;

public sealed class PartnerLeadService(PortalDbContext db, IAmoCrmService amoCrm, TimeProvider clock,
    PartnerPortal.Application.Workspace.IWorkspaceService workspace) : IPartnerLeadService
{
    private const string FallbackStatus = "В обработке";
    private async Task<Partner> PartnerAsync(int id, CancellationToken ct) =>
        await db.Partners.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new PortalNotFoundException("Partner not found.");

    private async Task<Dictionary<(long Pipeline, long Status), StatusMapping>> MappingsAsync(CancellationToken ct) =>
        (await db.StatusMappings.AsNoTracking().ToArrayAsync(ct)).ToDictionary(s => (s.AmoPipelineId, s.AmoStatusId));
    private static StatusMapping? Mapping(AmoLeadDto lead, Dictionary<(long Pipeline, long Status), StatusMapping> mappings) =>
        mappings.GetValueOrDefault((lead.AmoPipelineId, lead.AmoStatusId)) ?? mappings.GetValueOrDefault((0, lead.AmoStatusId));
    private static string Category(AmoLeadDto lead, Dictionary<(long Pipeline, long Status), StatusMapping> mappings) =>
        Mapping(lead, mappings)?.Category ?? (lead.AmoStatusId == 142 ? "Won" : lead.AmoStatusId == 143 ? "Lost" : "Active");

    private static bool Visible(AmoLeadDto lead, Dictionary<(long Pipeline, long Status), StatusMapping> mappings) =>
        Mapping(lead, mappings)?.IsVisible ?? true;
    private static PartnerLeadDto Public(AmoLeadDto lead, Dictionary<(long Pipeline, long Status), StatusMapping> mappings) =>
        new(lead.Id, lead.CustomerName, lead.Service,
            Mapping(lead, mappings)?.PublicName ?? FallbackStatus,
            lead.Price, lead.CreatedAt, lead.UpdatedAt);

    private async Task<(Partner Partner, AmoLeadDto[] Leads, Dictionary<(long Pipeline, long Status), StatusMapping> Mappings)> LoadAsync(int id, CancellationToken ct)
    {
        var partner = await PartnerAsync(id, ct);
        var mappings = await MappingsAsync(ct);
        var leads = await amoCrm.GetPartnerLeadsAsync(new(partner.AmoPartnerIdentifier, partner.AmoTag), ct);
        await workspace.ObserveAsync(id, leads.Where(l => Visible(l, mappings)).ToArray(), ct);
        return (partner, leads.Where(l => Visible(l, mappings)).OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id).ToArray(), mappings);
    }

    public async Task<PagedResult<PartnerLeadDto>> ListAsync(int partnerId, LeadQuery query, CancellationToken cancellationToken)
    {
        var data = await LoadAsync(partnerId, cancellationToken);
        var scoped = data.Leads.AsEnumerable();
        if (query.Category is { } category) scoped = scoped.Where(l => string.Equals(Category(l, data.Mappings), category, StringComparison.OrdinalIgnoreCase));
        var leads = scoped.Select(l => Public(l, data.Mappings));
        if (!string.IsNullOrWhiteSpace(query.Search)) leads = leads.Where(l => l.CustomerName.Contains(query.Search.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.Status)) leads = leads.Where(l => string.Equals(l.Status, query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.Service)) leads = leads.Where(l => string.Equals(l.Service, query.Service.Trim(), StringComparison.OrdinalIgnoreCase));
        if (query.DateFrom is { } from) leads = leads.Where(l => DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) >= from);
        if (query.DateTo is { } to) leads = leads.Where(l => DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) <= to);
        leads = query.Sort switch
        {
            "oldest" => leads.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id),
            "value" => leads.OrderByDescending(l => l.Price).ThenByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id),
            _ => leads.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
        };
        var filtered = leads.ToArray();
        var offset = ((long)query.Page - 1) * query.PageSize;
        var page = offset >= filtered.Length ? [] : filtered.Skip((int)offset).Take(query.PageSize).ToArray();
        return new(page, filtered.Length, query.Page, query.PageSize);
    }

    public async Task<PartnerLeadDto> GetAsync(int partnerId, long leadId, CancellationToken cancellationToken)
    {
        var partner = await PartnerAsync(partnerId, cancellationToken);
        var lead = await amoCrm.GetPartnerLeadByIdAsync(leadId, new(partner.AmoPartnerIdentifier, partner.AmoTag), cancellationToken);
        var mappings = await MappingsAsync(cancellationToken);
        if (lead is null || !Visible(lead, mappings)) throw new PortalNotFoundException("Lead not found.");
        await workspace.ObserveAsync(partnerId, [lead], cancellationToken);
        return Public(lead, mappings);
    }

    public Task<DashboardDto> DashboardAsync(int partnerId, CancellationToken cancellationToken) =>
        DashboardAsync(partnerId, new DashboardQuery(), cancellationToken);

    public async Task<DashboardDto> DashboardAsync(int partnerId, DashboardQuery query, CancellationToken cancellationToken)
    {
        var data = await LoadAsync(partnerId, cancellationToken);
        var today = clock.GetUtcNow();
        var currentMonth = new DateOnly(today.Year, today.Month, 1);
        var from = query.Period switch { "month" => currentMonth, "3" => currentMonth.AddMonths(-2), "6" => currentMonth.AddMonths(-5), "custom" => query.DateFrom, _ => null };
        var to = query.Period == "all" ? null : query.Period == "custom" ? query.DateTo : new DateOnly(today.Year, today.Month, today.Day);
        var cohort = data.Leads.Where(l => (from is null || DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) >= from)
            && (to is null || DateOnly.FromDateTime(l.CreatedAt.ToUniversalTime()) <= to)).ToArray();
        var won = cohort.Count(l => Category(l, data.Mappings) == "Won");
        var firstMonth = from is { } start ? new DateOnly(start.Year, start.Month, 1) : currentMonth.AddMonths(-5);
        var lastMonth = to is { } endDate ? new DateOnly(endDate.Year, endDate.Month, 1) : currentMonth;
        var monthCount = (lastMonth.Year - firstMonth.Year) * 12 + lastMonth.Month - firstMonth.Month + 1;
        if (query.Period == "all" && cohort.Length > 0)
        {
            var earliest = cohort.Min(l => l.CreatedAt.ToUniversalTime());
            firstMonth = new DateOnly(earliest.Year, earliest.Month, 1);
            // Bound the plot while retaining all-time totals. UI explicitly labels the chart window.
            if (firstMonth < currentMonth.AddMonths(-119)) firstMonth = currentMonth.AddMonths(-119);
            monthCount = Math.Max(6, (currentMonth.Year - firstMonth.Year) * 12 + currentMonth.Month - firstMonth.Month + 1);
            firstMonth = currentMonth.AddMonths(1 - monthCount);
        }
        var months = Enumerable.Range(0, Math.Max(1, monthCount)).Select(offset =>
        {
            var month = firstMonth.AddMonths(offset);
            var end = month.AddMonths(1);
            return new LeadMonthDto(month, cohort.Count(lead =>
                DateOnly.FromDateTime(lead.CreatedAt.ToUniversalTime()) >= month &&
                DateOnly.FromDateTime(lead.CreatedAt.ToUniversalTime()) < end));
        }).ToArray();
        return new(data.Partner.Name, cohort.Length, cohort.Count(l => Category(l, data.Mappings) == "Active"),
            won, cohort.Take(5).Select(l => Public(l, data.Mappings)).ToArray(),
            cohort.Count(l => Category(l, data.Mappings) == "Lost"),
            cohort.Length == 0 ? 0 : Math.Round(100m * won / cohort.Length, 1), months,
            cohort.Select(l => (DateTime?)l.UpdatedAt).Max(), today.UtcDateTime,
            cohort.GroupBy(l => new { Status = Public(l, data.Mappings).Status, Category = Category(l, data.Mappings) })
                .Select(g => new LeadStatusCountDto(g.Key.Status, g.Count(), g.Key.Category)).ToArray(), from, to);
    }

    public async Task<LeadFiltersDto> FiltersAsync(int partnerId, CancellationToken cancellationToken)
    {
        var data = await LoadAsync(partnerId, cancellationToken);
        return new(data.Leads.Select(l => Public(l, data.Mappings).Status).Distinct().Order().ToArray(),
            data.Leads.Select(l => l.Service).OfType<string>().Distinct().Order().ToArray(),
            data.Mappings.Values.Where(s => s.IsVisible && (s.AmoPipelineId == 0 || data.Leads.Any(l => l.AmoPipelineId == s.AmoPipelineId)))
                .OrderBy(s => s.SortOrder).ThenBy(s => s.Id).Select(s => s.PublicName).Distinct().ToArray());
    }
}
