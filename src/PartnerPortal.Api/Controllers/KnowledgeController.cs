using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Knowledge;
using PartnerPortal.Application.Partners;

namespace PartnerPortal.Api.Controllers;

[ApiController, Authorize(Policy = "Partner"), Route("api/knowledge")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class KnowledgeController(IKnowledgeService knowledge) : ControllerBase
{
    private int UserId => ((CurrentUserDto)HttpContext.Items[PortalCookieEvents.AccountItem]!).Id;
    [HttpGet("categories")] public Task<KnowledgeCategoryDto[]> Categories(CancellationToken ct) => knowledge.CategoriesAsync(false, ct);
    [HttpGet("filters")] public Task<KnowledgeFiltersDto> Filters(CancellationToken ct) => knowledge.FiltersAsync(false, ct);
    [HttpGet] public Task<PagedResult<KnowledgeMaterialDto>> List([FromQuery] KnowledgeQuery query, CancellationToken ct) => knowledge.ListAsync(query, UserId, false, ct);
    [HttpGet("{id:int:min(1)}")] public Task<KnowledgeMaterialDto> Get(int id, CancellationToken ct) => knowledge.GetAsync(id, UserId, false, ct);
    [HttpPut("{id:int:min(1)}/favorite")] public async Task<IActionResult> Favorite(int id, CancellationToken ct) { await knowledge.FavoriteAsync(id, UserId, true, ct); return NoContent(); }
    [HttpDelete("{id:int:min(1)}/favorite")] public async Task<IActionResult> Unfavorite(int id, CancellationToken ct) { await knowledge.FavoriteAsync(id, UserId, false, ct); return NoContent(); }
}

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/knowledge")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminKnowledgeController(IKnowledgeService knowledge) : ControllerBase
{
    private int UserId => ((CurrentUserDto)HttpContext.Items[PortalCookieEvents.AccountItem]!).Id;
    [HttpGet("categories")] public Task<KnowledgeCategoryDto[]> Categories(CancellationToken ct) => knowledge.CategoriesAsync(true, ct);
    [HttpGet("filters")] public Task<KnowledgeFiltersDto> Filters(CancellationToken ct) => knowledge.FiltersAsync(true, ct);
    [HttpGet] public Task<PagedResult<KnowledgeMaterialDto>> List([FromQuery] KnowledgeQuery query, CancellationToken ct) => knowledge.ListAsync(query, UserId, true, ct);
    [HttpGet("{id:int:min(1)}")] public Task<KnowledgeMaterialDto> Get(int id, CancellationToken ct) => knowledge.GetAsync(id, UserId, true, ct);
    [HttpPost("categories")] public Task<KnowledgeCategoryDto> CreateCategory(KnowledgeCategoryRequest request, CancellationToken ct) => knowledge.SaveCategoryAsync(null, request, ct);
    [HttpPut("categories/{id:int:min(1)}")] public Task<KnowledgeCategoryDto> UpdateCategory(int id, KnowledgeCategoryRequest request, CancellationToken ct) => knowledge.SaveCategoryAsync(id, request, ct);
    [HttpPost] public Task<KnowledgeMaterialDto> Create(KnowledgeMaterialRequest request, CancellationToken ct) => knowledge.SaveMaterialAsync(null, request, UserId, ct);
    [HttpPut("{id:int:min(1)}")] public Task<KnowledgeMaterialDto> Update(int id, KnowledgeMaterialRequest request, CancellationToken ct) => knowledge.SaveMaterialAsync(id, request, UserId, ct);
    [HttpPost("seed")] public async Task<object> Seed(CancellationToken ct) => new { added = await knowledge.SeedAsync(UserId, ct) };
}
