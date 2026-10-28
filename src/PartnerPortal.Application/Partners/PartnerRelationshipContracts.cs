using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Application.Partners;

public sealed class PartnerContactRequest
{
    [Required, StringLength(200)] public string Name { get; init; } = "";
    [StringLength(200)] public string? Position { get; init; }
    [StringLength(50), Phone] public string? Phone { get; init; }
    [StringLength(254), EmailAddress] public string? Email { get; init; }
    public bool IsArchived { get; init; }
    [Range(0, int.MaxValue)] public int Revision { get; init; }
}
public sealed record PartnerContactDto(int Id, string Name, string? Position, string? Phone, string? Email, bool IsArchived, int Revision);
public sealed class PartnerAssignmentRequest
{
    [Range(1, int.MaxValue)] public int? UserId { get; init; }
    [Range(0, int.MaxValue)] public int Revision { get; init; }
}
public sealed record PartnerManagerChangeDto(int Id, int? PreviousUserId, string? PreviousLogin,
    int? NewUserId, string? NewLogin, int ActorUserId, string ActorLogin, DateTime OccurredAt);
public sealed record PartnerAssignmentDto(int? UserId, string? Login, bool? IsActive, int Revision, PartnerManagerChangeDto[] History);
