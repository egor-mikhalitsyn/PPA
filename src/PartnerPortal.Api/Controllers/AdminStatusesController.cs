using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Api.Controllers;

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/statuses")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminStatusesController(IStatusAdminService statuses) : ControllerBase
{
    [HttpGet] public Task<StatusDto[]> List(CancellationToken ct) => statuses.ListAsync(ct);
    [HttpPost] public Task<StatusDto> Create(StatusRequest request, CancellationToken ct) => statuses.SaveAsync(null, request, ct);
    [HttpPut("{id:int:min(1)}")] public Task<StatusDto> Update(int id, StatusRequest request, CancellationToken ct) => statuses.SaveAsync(id, request, ct);
    [HttpGet("/api/admin/audit")] public Task<PagedResult<AuditDto>> Audit([FromQuery] PartnerListQuery query, CancellationToken ct) => statuses.AuditAsync(query, ct);
}
