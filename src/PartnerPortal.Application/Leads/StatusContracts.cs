using System.ComponentModel.DataAnnotations;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Application.Leads;

public sealed class StatusRequest
{
    [Range(0, long.MaxValue)] public long AmoPipelineId { get; init; }
    [Range(1, long.MaxValue)] public long AmoStatusId { get; init; }
    [Required, StringLength(100)] public string PublicName { get; init; } = string.Empty;
    public bool IsVisible { get; init; }
    [Range(0, 10000)] public int SortOrder { get; init; }
    [Required, RegularExpression("^(Active|Won|Lost)$")] public string Category { get; init; } = "Active";
}
public sealed record StatusDto(int Id, long AmoPipelineId, long AmoStatusId, string PublicName, bool IsVisible, int SortOrder, string Category);
public sealed record AuditDto(long Id, string? Actor, string Action, string TargetType, int TargetId, DateTime OccurredAt);
public interface IStatusAdminService
{
    Task<StatusDto[]> ListAsync(CancellationToken ct);
    Task<StatusDto> SaveAsync(int? id, StatusRequest request, CancellationToken ct);
    Task<PagedResult<AuditDto>> AuditAsync(PartnerListQuery query, CancellationToken ct);
}
