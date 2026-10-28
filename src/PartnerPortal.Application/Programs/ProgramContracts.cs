using System.ComponentModel.DataAnnotations;
using PartnerPortal.Application.Workspace;

namespace PartnerPortal.Application.Programs;

public sealed class ProgramSettingsRequest : IValidatableObject
{
    [Required, StringLength(80)] public string Name { get; init; } = "";
    [Required, StringLength(150)] public string CompanyName { get; init; } = "";
    [Required, StringLength(1000)] public string Description { get; init; } = "";
    [StringLength(2000)] public string? WebsiteUrl { get; init; }
    [StringLength(2000)] public string? SupportUrl { get; init; }
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")] public string PrimaryColor { get; init; } = "#1261ff";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var (value, name) in new[] { (WebsiteUrl, nameof(WebsiteUrl)), (SupportUrl, nameof(SupportUrl)) })
            if (!string.IsNullOrWhiteSpace(value) && (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo != ""))
                yield return new("Используйте ссылку HTTP(S) без данных авторизации.", [name]);
        if (System.Text.RegularExpressions.Regex.IsMatch(PrimaryColor ?? "", "^#[0-9a-fA-F]{6}$"))
        {
            // Navigation and primary buttons use white text; preserve WCAG AA contrast.
            double Linear(int component) { var s = component / 255d; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); }
            var luminance = .2126 * Linear(Convert.ToInt32(PrimaryColor!.Substring(1, 2), 16)) + .7152 * Linear(Convert.ToInt32(PrimaryColor.Substring(3, 2), 16)) + .0722 * Linear(Convert.ToInt32(PrimaryColor.Substring(5, 2), 16));
            if (1.05 / (luminance + .05) < 4.5) yield return new("Выберите более тёмный цвет, чтобы белый текст оставался читаемым.", [nameof(PrimaryColor)]);
        }
    }
}
public sealed record ProgramSettingsDto(string Name, string CompanyName, string Description, string? WebsiteUrl, string? SupportUrl, string PrimaryColor);
public sealed class OfferingRequest : IValidatableObject
{
    [Required, StringLength(100)] public string Code { get; init; } = "";
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Required, StringLength(2000)] public string Description { get; init; } = "";
    [StringLength(1000)] public string Audience { get; init; } = "";
    public string[] Questions { get; init; } = [];
    [Range(0, 10000)] public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Questions is null || Questions.Length > 15 || Questions.Any(q => string.IsNullOrWhiteSpace(q) || q.Length > 300))
            yield return new("Укажите до 15 вопросов длиной не более 300 символов.", [nameof(Questions)]);
    }
}
public sealed record OfferingDto(int Id, string Code, string Name, string Description, string Audience, string[] Questions, int SortOrder, bool IsActive);
public interface IProgramService
{
    Task<ProgramSettingsDto> SettingsAsync(CancellationToken ct);
    Task<ProgramSettingsDto> SaveSettingsAsync(ProgramSettingsRequest request, CancellationToken ct);
    Task<OfferingDto[]> OfferingsAsync(bool admin, CancellationToken ct);
    Task<OfferingDto> SaveOfferingAsync(int? id, OfferingRequest request, CancellationToken ct);
    Task<TermsDto[]> DefaultTermsAsync(CancellationToken ct);
    Task<TermsDto> AddDefaultTermsAsync(TermsRequest request, CancellationToken ct);
}
