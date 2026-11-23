using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Leads;

namespace PartnerPortal.Api.Controllers;

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminDashboardController(IChannelDashboardService dashboard) : ControllerBase
{
    [HttpGet]
    public Task<ChannelDashboardDto> Get([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        dashboard.DashboardAsync(query, cancellationToken);
}
