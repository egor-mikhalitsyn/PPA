using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Application.Partners;

public class UpdatePartnerRequest
{
    [RegularExpression("^(Company|Specialist|Referrer)$")]
    public string? PartnerType { get; init; }

    [RegularExpression("^(Regular|Key)$")]
    public string? Category { get; init; }

    [RegularExpression("^[ABCD]$")]
    public string? Segment { get; init; }

    [MaxLength(4)]
    public string[] CooperationModels { get; init; } = [];

    [Required, StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, StringLength(100), RegularExpression("^[a-zA-Z0-9][a-zA-Z0-9._-]*$")]
    public string Login { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string AmoPartnerIdentifier { get; init; } = string.Empty;

    [StringLength(200)]
    public string? AmoTag { get; init; }
}

public sealed class CreatePartnerRequest : UpdatePartnerRequest
{
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed class ResetPartnerPasswordRequest
{
    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed class PartnerListQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    [StringLength(200)]
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}

public sealed record PartnerAdminDto(
    int Id, string Name, string AmoPartnerIdentifier, string? AmoTag,
    string? Login, bool IsActive, bool? UserIsActive, DateTime CreatedAt, DateTime UpdatedAt, string? PartnerType = null, string? Category = null,
    string? Segment = null, string[]? CooperationModels = null);

public sealed record PagedResult<T>(IReadOnlyCollection<T> Items, int TotalCount, int Page, int PageSize);

public interface IPartnerAdminService
{
    Task<PartnerContactDto[]> ContactsAsync(int id, CancellationToken ct);
    Task<PartnerContactDto> SaveContactAsync(int id, int? contactId, PartnerContactRequest request, CancellationToken ct);
    Task<PartnerAssignmentDto> AssignmentAsync(int id, CancellationToken ct);
    Task<PartnerAssignmentDto> AssignAsync(int id, PartnerAssignmentRequest request, CancellationToken ct);
    Task<PartnerMemberDto[]> ManagerCandidatesAsync(CancellationToken ct);
    Task<PartnerMemberDto[]> MembersAsync(int id, CancellationToken ct);
    Task<PartnerPortal.Application.Organizations.CreatedInvitationDto> InviteAsync(int id, CancellationToken ct);
    Task SetMemberActiveAsync(int id, int userId, bool active, CancellationToken ct);
    Task<PagedResult<PartnerAdminDto>> ListAsync(PartnerListQuery query, CancellationToken cancellationToken);
    Task<PartnerAdminDto> GetAsync(int id, CancellationToken cancellationToken);
    Task<PartnerAdminDto> CreateAsync(CreatePartnerRequest request, CancellationToken cancellationToken);
    Task<PartnerAdminDto> UpdateAsync(int id, UpdatePartnerRequest request, CancellationToken cancellationToken);
    Task ResetPasswordAsync(int id, ResetPartnerPasswordRequest request, CancellationToken cancellationToken);
    Task DeactivateAsync(int id, CancellationToken cancellationToken);
    Task ActivateAsync(int id, CancellationToken cancellationToken);
}

public sealed record PartnerMemberDto(int Id, string Login, bool IsActive);
public sealed class PartnerMemberActiveRequest
{
    public bool IsActive { get; init; }
}
