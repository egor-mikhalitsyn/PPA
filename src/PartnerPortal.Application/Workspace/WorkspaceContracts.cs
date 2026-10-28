using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Application.Workspace;

public sealed record ManagerDto(string Name, string? TelegramUrl, string? MaxUrl);
public sealed class ManagerRequest : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 1)] public string Name { get; init; } = "";
    [StringLength(500)] public string? TelegramUrl { get; init; }
    [StringLength(500)] public string? MaxUrl { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!Allowed(TelegramUrl, "t.me", "telegram.me")) yield return new("Используйте HTTPS-ссылку Telegram.", [nameof(TelegramUrl)]);
        if (!Allowed(MaxUrl, "max.ru")) yield return new("Используйте HTTPS-ссылку MAX.", [nameof(MaxUrl)]);
    }
    private static bool Allowed(string? value, params string[] hosts) => string.IsNullOrWhiteSpace(value) ||
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo == "" && hosts.Contains(uri.Host);
}
public sealed class QuestionRequest
{
    [Range(1, long.MaxValue)] public long? LeadId { get; init; }
    [Required, StringLength(200, MinimumLength = 1)] public string Subject { get; init; } = "";
    [Required, StringLength(5000, MinimumLength = 1)] public string Body { get; init; } = "";
}
public sealed class AnswerRequest
{
    [Required, StringLength(5000, MinimumLength = 1)] public string Answer { get; init; } = "";
    [RegularExpression("^(Answered|Closed)$")] public string Status { get; init; } = "Answered";
}
public sealed record QuestionDto(int Id, int PartnerId, long? LeadId, string Subject, string Body, string? Answer, string Status, DateTime CreatedAt, DateTime? AnsweredAt);
public sealed class TermsRequest : IValidatableObject
{
    public DateOnly EffectiveFrom { get; init; }
    [RegularExpression("^(OneTime|Recurring)$")] public string Model { get; init; } = "Recurring";
    [Range(typeof(decimal), "0", "100")] public decimal Percent { get; init; }
    [Required, StringLength(2000, MinimumLength = 1)] public string Description { get; init; } = "";
    [StringLength(100)] public string Service { get; init; } = "";
    [Required, RegularExpression("^(Percent|Fixed)$")] public string Calculation { get; init; } = "Percent";
    [Range(typeof(decimal), "0", "1000000000")] public decimal FixedAmount { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EffectiveFrom == default) yield return new("Укажите дату начала действия условий.", [nameof(EffectiveFrom)]);
        if (Percent != decimal.Round(Percent, 2) || FixedAmount != decimal.Round(FixedAmount, 2))
            yield return new("Укажите суммы и проценты с точностью до двух знаков.");
        if (Calculation == "Fixed" && (FixedAmount <= 0 || Percent != 0))
            yield return new("Для фиксированной суммы укажите сумму больше нуля и нулевой процент.", [nameof(FixedAmount), nameof(Percent)]);
        if (Calculation == "Percent" && (Percent <= 0 || FixedAmount != 0))
            yield return new("Для процентного вознаграждения укажите процент больше нуля и нулевую фиксированную сумму.", [nameof(Percent), nameof(FixedAmount)]);
    }
}
public sealed record TermsDto(int Id, DateOnly EffectiveFrom, string Model, decimal Percent, string Description,
    string Service = "", string Calculation = "Percent", decimal FixedAmount = 0, bool IsDefault = false);
public sealed record RewardDto(int Id, long LeadId, string ReceiptId, decimal CustomerPayment, DateTime CustomerPaidAt, decimal Percent, decimal Amount, string Status, DateTime? ApprovedAt, DateTime? PaidAt, string? PayoutReference, string Calculation = "Percent");
public sealed record FinanceDto(TermsDto[] Terms, RewardDto[] Entries, decimal Accrued, decimal Approved, decimal Paid, bool PaymentsConfigured, string? SyncMessage, DateTime? SyncedAt);
public sealed class RewardTransitionRequest
{
    [Required, RegularExpression("^(Approved|Paid)$")] public string Status { get; init; } = "Approved";
    [StringLength(200)] public string? PayoutReference { get; init; }
}
public sealed record HistoryDto(long Id, string Kind, string Status, DateTime ObservedAt, DateTime SourceUpdatedAt);
public sealed record NotificationDto(long Id, string Title, string Href, DateTime CreatedAt, DateTime? ReadAt);
public sealed record NotificationsDto(NotificationDto[] Items, int UnreadCount);
public sealed record ProgressDto(int MaterialId, DateTime ReadAt, bool IsCurrent);
public sealed class ResourceRequest : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 1)] public string Title { get; init; } = "";
    [Required, StringLength(1000, MinimumLength = 1)] public string Summary { get; init; } = "";
    [Required, StringLength(50000, MinimumLength = 1)] public string Body { get; init; } = "";
    [StringLength(100)] public string Service { get; init; } = "";
    [StringLength(2000)] public string? SourceUrl { get; init; }
    public bool IsPublished { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!string.IsNullOrWhiteSpace(SourceUrl) && (!Uri.TryCreate(SourceUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo != ""))
            yield return new("Укажите HTTP(S)-ссылку на источник.", [nameof(SourceUrl)]);
    }
}
public sealed record ResourceDto(int Id, string ShareKey, string Title, string Summary, string Body, string Service, string? SourceUrl, bool IsPublished, DateTime UpdatedAt);
public interface IWorkspaceService
{
    Task<ManagerDto?> ManagerAsync(int partnerId, CancellationToken ct);
    Task<ManagerDto> SaveManagerAsync(int partnerId, ManagerRequest request, CancellationToken ct);
    Task<QuestionDto[]> QuestionsAsync(int? partnerId, CancellationToken ct);
    Task<QuestionDto> QuestionAsync(int partnerId, QuestionRequest request, CancellationToken ct);
    Task<QuestionDto> AnswerAsync(int id, AnswerRequest request, CancellationToken ct);
    Task<TermsDto> AddTermsAsync(int partnerId, TermsRequest request, CancellationToken ct);
    Task<FinanceDto> FinanceAsync(int partnerId, CancellationToken ct);
    Task TransitionRewardAsync(int partnerId, int id, RewardTransitionRequest request, CancellationToken ct);
    Task ObserveAsync(int partnerId, IReadOnlyCollection<PartnerPortal.Application.AmoCrm.AmoLeadDto> leads, CancellationToken ct);
    Task<HistoryDto[]> HistoryAsync(int partnerId, long leadId, CancellationToken ct);
    Task<NotificationsDto> NotificationsAsync(int partnerId, CancellationToken ct);
    Task ReadNotificationAsync(int partnerId, long id, CancellationToken ct);
    Task<ProgressDto[]> ProgressAsync(int userId, CancellationToken ct);
    Task MarkReadAsync(int userId, int materialId, bool read, CancellationToken ct);
    Task<ResourceDto[]> ResourcesAsync(bool admin, CancellationToken ct);
    Task<ResourceDto> ResourceAsync(string key, CancellationToken ct);
    Task<ResourceDto> SaveResourceAsync(int? id, ResourceRequest request, CancellationToken ct);
}
