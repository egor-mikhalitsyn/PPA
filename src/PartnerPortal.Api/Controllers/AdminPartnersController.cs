using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Api.Controllers;

[ApiController]
[Authorize(Policy = "Admin")]
[Route("api/admin/partners")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminPartnersController(IPartnerAdminService partners) : ControllerBase
{
    [HttpGet("manager-candidates")]
    public Task<PartnerMemberDto[]> ManagerCandidates(CancellationToken ct) => partners.ManagerCandidatesAsync(ct);
    [HttpGet("{id:int:min(1)}/contacts")]
    public Task<PartnerContactDto[]> Contacts(int id, CancellationToken ct) => partners.ContactsAsync(id, ct);
    [HttpPost("{id:int:min(1)}/contacts")]
    public Task<PartnerContactDto> AddContact(int id, PartnerContactRequest request, CancellationToken ct) => partners.SaveContactAsync(id, null, request, ct);
    [HttpPut("{id:int:min(1)}/contacts/{contactId:int:min(1)}")]
    public Task<PartnerContactDto> EditContact(int id, int contactId, PartnerContactRequest request, CancellationToken ct) => partners.SaveContactAsync(id, contactId, request, ct);
    [HttpGet("{id:int:min(1)}/assignment")]
    public Task<PartnerAssignmentDto> Assignment(int id, CancellationToken ct) => partners.AssignmentAsync(id, ct);
    [HttpPut("{id:int:min(1)}/assignment")]
    public Task<PartnerAssignmentDto> Assign(int id, PartnerAssignmentRequest request, CancellationToken ct) => partners.AssignAsync(id, request, ct);
    [HttpGet("{id:int:min(1)}/members")]
    public Task<PartnerMemberDto[]> Members(int id, CancellationToken ct) => partners.MembersAsync(id, ct);

    [HttpPost("{id:int:min(1)}/invitations")]
    public Task<PartnerPortal.Application.Organizations.CreatedInvitationDto> Invite(int id, CancellationToken ct) => partners.InviteAsync(id, ct);

    [HttpPut("{id:int:min(1)}/members/{userId:int:min(1)}/active")]
    public async Task<IActionResult> MemberActive(int id, int userId, PartnerMemberActiveRequest request, CancellationToken ct)
    {
        await partners.SetMemberActiveAsync(id, userId, request.IsActive, ct);
        return NoContent();
    }
    /// <summary>List partners with pagination, search and optional activity filter.</summary>
    [HttpGet]
    public Task<PagedResult<PartnerAdminDto>> List([FromQuery] PartnerListQuery query, CancellationToken cancellationToken) =>
        partners.ListAsync(query, cancellationToken);

    /// <summary>Get partner details and the managed account login.</summary>
    [HttpGet("{id:int:min(1)}")]
    public Task<PartnerAdminDto> Get(int id, CancellationToken cancellationToken) => partners.GetAsync(id, cancellationToken);

    /// <summary>Create a partner and a linked Partner account atomically. Requires CSRF.</summary>
    [HttpPost]
    [ProducesResponseType<PartnerAdminDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PartnerAdminDto>> Create(CreatePartnerRequest request, CancellationToken cancellationToken)
    {
        var partner = await partners.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = partner.Id }, partner);
    }

    /// <summary>Edit partner identity and account login, preserving password and activity. Requires CSRF.</summary>
    [HttpPut("{id:int:min(1)}")]
    [ProducesResponseType<PartnerAdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<PartnerAdminDto> Update(int id, UpdatePartnerRequest request, CancellationToken cancellationToken) =>
        partners.UpdateAsync(id, request, cancellationToken);

    /// <summary>Replace a partner password and invalidate previous sessions. Requires CSRF.</summary>
    [HttpPost("{id:int:min(1)}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(int id, ResetPartnerPasswordRequest request, CancellationToken cancellationToken)
    {
        await partners.ResetPasswordAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Soft-deactivate a partner and all linked accounts. Requires CSRF.</summary>
    [HttpPost("{id:int:min(1)}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await partners.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Reactivate the managed Partner account; previous sessions stay invalid.</summary>
    [HttpPost("{id:int:min(1)}/activate")]
    public async Task<IActionResult> Activate(int id, CancellationToken ct)
    {
        await partners.ActivateAsync(id, ct); return NoContent();
    }
}
