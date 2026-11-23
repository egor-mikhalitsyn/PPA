using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Api.Controllers;

[ApiController]
[Authorize(Policy = "Partner")]
[Route("api/leads")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LeadsController(IPartnerLeadService leads) : ControllerBase
{
    private int PartnerId => ((CurrentUserDto)HttpContext.Items[PortalCookieEvents.AccountItem]!).PartnerId!.Value;
    [HttpGet] public Task<PagedResult<PartnerLeadDto>> List([FromQuery] LeadQuery query, CancellationToken ct) => leads.ListAsync(PartnerId, query, ct);
    [HttpGet("filters")] public Task<LeadFiltersDto> Filters(CancellationToken ct) => leads.FiltersAsync(PartnerId, ct);
    [HttpGet("{id:long:min(1)}")] public Task<PartnerLeadDto> Get(long id, CancellationToken ct) => leads.GetAsync(PartnerId, id, ct);
    [HttpGet("/api/dashboard")] public Task<DashboardDto> Dashboard([FromQuery] DashboardQuery query, CancellationToken ct) => leads.DashboardAsync(PartnerId, query, ct);
}
