using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Programs;
using PartnerPortal.Application.Workspace;

namespace PartnerPortal.Api.Controllers;

[ApiController, AllowAnonymous, Route("api/public/program")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PublicProgramController(IProgramService program) : ControllerBase
{
    [HttpGet] public Task<ProgramSettingsDto> Settings(CancellationToken ct) => program.SettingsAsync(ct);
}

[ApiController, Authorize, Route("api/program")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProgramController(IProgramService program) : ControllerBase
{
    [HttpGet("offerings")] public Task<OfferingDto[]> Offerings(CancellationToken ct) => program.OfferingsAsync(false, ct);
}

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/program")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminProgramController(IProgramService program) : ControllerBase
{
    [HttpGet] public Task<ProgramSettingsDto> Settings(CancellationToken ct) => program.SettingsAsync(ct);
    [HttpPut] public Task<ProgramSettingsDto> Save(ProgramSettingsRequest request, CancellationToken ct) => program.SaveSettingsAsync(request, ct);
    [HttpGet("offerings")] public Task<OfferingDto[]> Offerings(CancellationToken ct) => program.OfferingsAsync(true, ct);
    [HttpPost("offerings")] public Task<OfferingDto> Create(OfferingRequest request, CancellationToken ct) => program.SaveOfferingAsync(null, request, ct);
    [HttpPut("offerings/{id:int:min(1)}")] public Task<OfferingDto> Update(int id, OfferingRequest request, CancellationToken ct) => program.SaveOfferingAsync(id, request, ct);
    [HttpGet("reward-rules")] public Task<TermsDto[]> Rules(CancellationToken ct) => program.DefaultTermsAsync(ct);
    [HttpPost("reward-rules")] public Task<TermsDto> Rule(TermsRequest request, CancellationToken ct) => program.AddDefaultTermsAsync(request, ct);
}
