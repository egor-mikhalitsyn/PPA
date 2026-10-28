using System.ComponentModel.DataAnnotations;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Application.Knowledge;

public sealed class KnowledgeQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 24;
    [StringLength(200)] public string? Search { get; init; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; init; }
    [StringLength(100)] public string? Service { get; init; }
    [StringLength(200)] public string? Scenario { get; init; }
    [RegularExpression("^(Article|Script|Video|Case)$")] public string? Kind { get; init; }
    public bool Favorites { get; init; }
    public bool StartHere { get; init; }
}

public sealed class KnowledgeCategoryRequest
{
    [Required, StringLength(100)] public string Name { get; init; } = string.Empty;
    [StringLength(500)] public string Description { get; init; } = string.Empty;
    [Range(0, 10000)] public int SortOrder { get; init; }
    public bool IsPublished { get; init; }
}

public sealed class KnowledgeMaterialRequest : IValidatableObject
{
    [Range(1, int.MaxValue)] public int CategoryId { get; init; }
    [Required, StringLength(200)] public string Title { get; init; } = string.Empty;
    [Required, StringLength(1000)] public string Summary { get; init; } = string.Empty;
    [Required, StringLength(50000)] public string Body { get; init; } = string.Empty;
    [Required, RegularExpression("^(Article|Script|Video|Case)$")] public string Kind { get; init; } = "Article";
    [StringLength(100)] public string Service { get; init; } = string.Empty;
    [StringLength(200)] public string Scenario { get; init; } = string.Empty;
    public string[] Tags { get; init; } = [];
    [StringLength(10000)] public string? ShortScript { get; init; }
    [StringLength(10000)] public string? LongScript { get; init; }
    [StringLength(2000)] public string? SourceUrl { get; init; }
    [Range(0, 10000)] public int SortOrder { get; init; }
    public bool IsPublished { get; init; }
    public bool IsStartHere { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags is null || Tags.Length > 20 || Tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Length > 100))
            yield return new("Укажите до 20 тегов длиной не более 100 символов.", [nameof(Tags)]);
        if (Kind == "Script" && (string.IsNullOrWhiteSpace(ShortScript) || string.IsNullOrWhiteSpace(LongScript)))
            yield return new("Для скрипта нужны короткий и развёрнутый варианты.", [nameof(ShortScript), nameof(LongScript)]);
        if (!string.IsNullOrWhiteSpace(SourceUrl) && (!Uri.TryCreate(SourceUrl, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(uri.UserInfo)))
            yield return new("Укажите ссылку HTTP или HTTPS без данных авторизации.", [nameof(SourceUrl)]);
    }
}

public sealed record KnowledgeCategoryDto(int Id, string Name, string Description, int SortOrder, bool IsPublished);
public sealed record KnowledgeMaterialDto(int Id, int CategoryId, string CategoryName, string Title,
    string Summary, string Body, string Kind, string Service, string Scenario, string[] Tags,
    string? ShortScript, string? LongScript, string? SourceUrl, int SortOrder,
    bool IsPublished, bool IsStartHere, bool IsFavorite, DateTime UpdatedAt, string? UpdatedBy);
public sealed record KnowledgeFiltersDto(string[] Services, string[] Scenarios);

public interface IKnowledgeService
{
    Task<KnowledgeCategoryDto[]> CategoriesAsync(bool admin, CancellationToken ct);
    Task<KnowledgeFiltersDto> FiltersAsync(bool admin, CancellationToken ct);
    Task<PagedResult<KnowledgeMaterialDto>> ListAsync(KnowledgeQuery query, int userId, bool admin, CancellationToken ct);
    Task<KnowledgeMaterialDto> GetAsync(int id, int userId, bool admin, CancellationToken ct);
    Task FavoriteAsync(int id, int userId, bool favorite, CancellationToken ct);
    Task<KnowledgeCategoryDto> SaveCategoryAsync(int? id, KnowledgeCategoryRequest request, CancellationToken ct);
    Task<KnowledgeMaterialDto> SaveMaterialAsync(int? id, KnowledgeMaterialRequest request, int userId, CancellationToken ct);
    Task<int> SeedAsync(int? userId, CancellationToken ct);
}
