using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Application.Organizations;

public interface IOrganizationContext
{
    int Id { get; }
}

public sealed class RegisterOrganizationRequest
{
    [Required, StringLength(150)] public string CompanyName { get; init; } = "";
    [Required, RegularExpression("^[a-z][a-z0-9-]{2,47}$")] public string Slug { get; init; } = "";
    [Required, StringLength(100, MinimumLength = 3)] public string Login { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; init; } = "";
}
public sealed class AcceptInvitationRequest
{
    [Required, StringLength(64, MinimumLength = 64)] public string Token { get; init; } = "";
    [Required, StringLength(100, MinimumLength = 3)] public string Login { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; init; } = "";
}
public sealed record OrganizationDto(int Id, string Slug, string Name, bool IsOwner);
public sealed record RegisteredOrganizationDto(string Slug);
public sealed record OrganizationMemberDto(int Id, string Login, bool IsActive, bool IsOwner);
public sealed record CreatedInvitationDto(string Token, DateTime ExpiresAt);
public interface IOrganizationService
{
    Task<RegisteredOrganizationDto> RegisterAsync(RegisterOrganizationRequest request, CancellationToken ct);
    Task<OrganizationDto> CurrentAsync(CancellationToken ct);
    Task<OrganizationMemberDto[]> MembersAsync(CancellationToken ct);
    Task<CreatedInvitationDto> InviteAsync(CancellationToken ct);
    Task AcceptAsync(AcceptInvitationRequest request, CancellationToken ct);
    Task SetMemberActiveAsync(int id, bool active, CancellationToken ct);
}
