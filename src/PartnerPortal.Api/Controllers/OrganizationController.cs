using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PartnerPortal.Application.Organizations;

namespace PartnerPortal.Api.Controllers;

[ApiController, Route("api/organizations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OrganizationController(IOrganizationService organizations) : ControllerBase
{
    [AllowAnonymous, HttpPost("register"), EnableRateLimiting("registration")]
    public Task<RegisteredOrganizationDto> Register(RegisterOrganizationRequest request, CancellationToken ct) => organizations.RegisterAsync(request, ct);
    [AllowAnonymous, HttpPost("accept-invitation"), EnableRateLimiting("registration")]
    public async Task<IActionResult> Accept(AcceptInvitationRequest request, CancellationToken ct) { await organizations.AcceptAsync(request, ct); return NoContent(); }
    [Authorize, HttpGet("current")] public Task<OrganizationDto> Current(CancellationToken ct) => organizations.CurrentAsync(ct);
    [Authorize(Policy = "Admin"), HttpGet("members")] public Task<OrganizationMemberDto[]> Members(CancellationToken ct) => organizations.MembersAsync(ct);
    [Authorize(Policy = "Admin"), HttpPost("invitations")] public Task<CreatedInvitationDto> Invite(CancellationToken ct) => organizations.InviteAsync(ct);
    [Authorize(Policy = "Admin"), HttpPut("members/{id:int:min(1)}/active")]
    public async Task<IActionResult> SetActive(int id, MemberActivation request, CancellationToken ct) { await organizations.SetMemberActiveAsync(id, request.IsActive, ct); return NoContent(); }
    public sealed record MemberActivation(bool IsActive);
}
