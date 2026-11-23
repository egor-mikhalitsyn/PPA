using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.AmoCrm;

namespace PartnerPortal.Api.Controllers;

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/integration")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AmoIntegrationController(IAmoIntegrationService integration, IAmoConfigurationService configuration) : ControllerBase
{
    [HttpGet("configuration")] public Task<AmoConfigurationDto> Configuration(CancellationToken ct) => configuration.GetAsync(ct);
    [HttpPut("configuration")] public async Task<IActionResult> SaveConfiguration(AmoConfigurationRequest request, CancellationToken ct) { await configuration.SaveAsync(request, ct); return NoContent(); }
    [HttpGet] public Task<AmoIntegrationDto> Status(CancellationToken ct) => integration.StatusAsync(ct);
    [HttpPost("connect")] public async Task<IActionResult> Connect(AmoConnectRequest request, CancellationToken ct) { await integration.ConnectAsync(request.Code, ct); return NoContent(); }
    [HttpPost("check")] public async Task<IActionResult> Check(CancellationToken ct) { await integration.CheckAsync(ct); return NoContent(); }
    [HttpGet("fields")] public Task<AmoFieldDto[]> Fields(CancellationToken ct) => integration.FieldsAsync(ct);
}
