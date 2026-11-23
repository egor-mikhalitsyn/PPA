using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Api.Controllers;

[ApiController]
[Authorize(Policy = "Admin")]
[Route("api/admin/partners/{partnerId:int:min(1)}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminPartnerLeadsController(IPartnerLeadService leads) : ControllerBase
{
    [HttpGet("leads")] public Task<PagedResult<PartnerLeadDto>> List(int partnerId, [FromQuery] LeadQuery query, CancellationToken ct) => leads.ListAsync(partnerId, query, ct);
    [HttpGet("leads/filters")] public Task<LeadFiltersDto> Filters(int partnerId, CancellationToken ct) => leads.FiltersAsync(partnerId, ct);
    [HttpGet("leads/{id:long:min(1)}")] public Task<PartnerLeadDto> Get(int partnerId, long id, CancellationToken ct) => leads.GetAsync(partnerId, id, ct);
    [HttpGet("dashboard")] public Task<DashboardDto> Dashboard(int partnerId, [FromQuery] DashboardQuery query, CancellationToken ct) => leads.DashboardAsync(partnerId, query, ct);
}
