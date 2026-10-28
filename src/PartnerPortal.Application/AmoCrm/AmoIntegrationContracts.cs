using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Application.AmoCrm;

public sealed record AmoIntegrationDto(bool UseMock, bool Configured, bool Connected, string? AccountUrl,
    DateTime? TokenExpiresAt, DateTime? LastSuccessAt, string? LastError, bool PaymentsConfigured, long PartnerFieldId, long ServiceFieldId);
public sealed class AmoConnectRequest
{ [Required, StringLength(8192, MinimumLength = 1)] public string Code { get; init; } = ""; }
public sealed record AmoFieldDto(long Id, string Name, string Type);
public class AmoConfigurationRequest
{
    public bool UseMock { get; init; } = true;
    [Required, RegularExpression("^(CustomField|Tag)$")] public string IdentificationMode { get; init; } = "CustomField";
    [StringLength(200)] public string BaseUrl { get; init; } = "";
    [StringLength(200)] public string ClientId { get; init; } = "";
    [StringLength(2048)] public string? ClientSecret { get; init; }
    [StringLength(2000)] public string RedirectUri { get; init; } = "";
    [Range(0, long.MaxValue)] public long PartnerFieldId { get; init; }
    [Range(0, long.MaxValue)] public long ServiceFieldId { get; init; }
    [Range(0, long.MaxValue)] public long CustomerNameFieldId { get; init; }
    [Range(0, long.MaxValue)] public long PaymentRecordsFieldId { get; init; }
    [Range(0, long.MaxValue)] public long PaymentAmountFieldId { get; init; }
    [Range(0, long.MaxValue)] public long PaymentDateFieldId { get; init; }
    [Range(0, long.MaxValue)] public long PaymentReferenceFieldId { get; init; }
    [Range(60, 86400)] public int PollIntervalSeconds { get; init; } = 300;
}
public sealed record AmoConfigurationDto(bool UseMock, string IdentificationMode, string BaseUrl, string ClientId, bool HasClientSecret,
    string RedirectUri, long PartnerFieldId, long ServiceFieldId, long CustomerNameFieldId, long PaymentRecordsFieldId,
    long PaymentAmountFieldId, long PaymentDateFieldId, long PaymentReferenceFieldId, int PollIntervalSeconds);
public interface IAmoConfigurationService
{
    Task<AmoConfigurationDto> GetAsync(CancellationToken ct);
    Task SaveAsync(AmoConfigurationRequest request, CancellationToken ct);
}
public interface IAmoIntegrationService
{
    Task<AmoIntegrationDto> StatusAsync(CancellationToken ct);
    Task ConnectAsync(string code, CancellationToken ct);
    Task CheckAsync(CancellationToken ct);
    Task<AmoFieldDto[]> FieldsAsync(CancellationToken ct);
}
