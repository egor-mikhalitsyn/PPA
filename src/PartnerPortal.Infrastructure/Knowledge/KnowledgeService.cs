using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Knowledge;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Knowledge;

public sealed class KnowledgeService(PortalDbContext db) : IKnowledgeService
{
    private IQueryable<KnowledgeMaterial> Materials(bool admin) => db.KnowledgeMaterials.AsNoTracking()
        .Include(m => m.Category).Where(m => admin || m.IsPublished && m.Category.IsPublished);
    private static KnowledgeCategoryDto Category(KnowledgeCategory c) => new(c.Id, c.Name, c.Description, c.SortOrder, c.IsPublished);
    private static KnowledgeMaterialDto Material(KnowledgeMaterial m, bool favorite, string? author) =>
        new(m.Id, m.CategoryId, m.Category.Name, m.Title, m.Summary, m.Body, m.Kind, m.Service,
            m.Scenario, m.Tags, m.ShortScript, m.LongScript, m.SourceUrl, m.SortOrder,
            m.IsPublished, m.IsStartHere, favorite, m.UpdatedAt, author);

    public async Task<KnowledgeCategoryDto[]> CategoriesAsync(bool admin, CancellationToken ct) =>
        (await db.KnowledgeCategories.AsNoTracking().Where(c => admin || c.IsPublished)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToArrayAsync(ct)).Select(Category).ToArray();

    public async Task<KnowledgeFiltersDto> FiltersAsync(bool admin, CancellationToken ct) =>
        new(await Materials(admin).Where(m => m.Service != "").Select(m => m.Service).Distinct().OrderBy(s => s).ToArrayAsync(ct),
            await Materials(admin).Where(m => m.Scenario != "").Select(m => m.Scenario).Distinct().OrderBy(s => s).ToArrayAsync(ct));

    public async Task<PagedResult<KnowledgeMaterialDto>> ListAsync(KnowledgeQuery query, int userId, bool admin, CancellationToken ct)
    {
        var materials = Materials(admin);
        if (query.CategoryId is { } category) materials = materials.Where(m => m.CategoryId == category);
        if (query.Kind is { } kind) materials = materials.Where(m => m.Kind == kind);
        if (!string.IsNullOrWhiteSpace(query.Service)) materials = materials.Where(m => m.Service == query.Service);
        if (!string.IsNullOrWhiteSpace(query.Scenario)) materials = materials.Where(m => m.Scenario == query.Scenario);
        if (query.StartHere) materials = materials.Where(m => m.IsStartHere);
        if (query.Favorites) materials = materials.Where(m => db.KnowledgeFavorites.Any(f => f.MaterialId == m.Id && f.UserId == userId));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            materials = materials.Where(m => m.Title.ToLower().Contains(search) || m.Summary.ToLower().Contains(search)
                || m.Body.ToLower().Contains(search) || (m.ShortScript != null && m.ShortScript.ToLower().Contains(search))
                || (m.LongScript != null && m.LongScript.ToLower().Contains(search))
                || m.Tags.Any(t => t.ToLower().Contains(search)));
        }
        var total = await materials.CountAsync(ct);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= total) return new([], total, query.Page, query.PageSize);
        var items = await materials.OrderBy(m => m.Category.SortOrder).ThenBy(m => m.SortOrder).ThenBy(m => m.Id)
            .Skip((int)offset).Take(query.PageSize).ToArrayAsync(ct);
        var ids = items.Select(m => m.Id).ToArray();
        var favorites = await db.KnowledgeFavorites.Where(f => f.UserId == userId && ids.Contains(f.MaterialId)).Select(f => f.MaterialId).ToArrayAsync(ct);
        // List cards need neither article bodies nor internal author identities.
        return new(items.Select(m => Material(m, favorites.Contains(m.Id), null) with { Body = "", ShortScript = null, LongScript = null }).ToArray(), total, query.Page, query.PageSize);
    }

    public async Task<KnowledgeMaterialDto> GetAsync(int id, int userId, bool admin, CancellationToken ct)
    {
        var material = await Materials(admin).SingleOrDefaultAsync(m => m.Id == id, ct)
            ?? throw new PortalNotFoundException("Материал не найден.");
        var favorite = await db.KnowledgeFavorites.AnyAsync(f => f.MaterialId == id && f.UserId == userId, ct);
        var author = admin ? await db.Users.Where(u => u.Id == material.UpdatedByUserId).Select(u => u.Login).SingleOrDefaultAsync(ct) : null;
        return Material(material, favorite, author);
    }

    public async Task FavoriteAsync(int id, int userId, bool favorite, CancellationToken ct)
    {
        if (!await Materials(false).AnyAsync(m => m.Id == id, ct)) throw new PortalNotFoundException("Материал не найден.");
        if (favorite)
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"KnowledgeFavorites\" (\"OrganizationId\", \"UserId\", \"MaterialId\") VALUES ({db.CurrentOrganizationId}, {userId}, {id}) ON CONFLICT DO NOTHING", ct);
        else await db.KnowledgeFavorites.Where(f => f.UserId == userId && f.MaterialId == id).ExecuteDeleteAsync(ct);
    }

    public async Task<KnowledgeCategoryDto> SaveCategoryAsync(int? id, KnowledgeCategoryRequest request, CancellationToken ct)
    {
        var category = id is { } key ? await db.KnowledgeCategories.FindAsync([key], ct)
            ?? throw new PortalNotFoundException("Категория не найдена.") : new KnowledgeCategory();
        if (id is null) db.KnowledgeCategories.Add(category);
        category.Name = request.Name.Trim(); category.Description = request.Description?.Trim() ?? string.Empty;
        category.SortOrder = request.SortOrder; category.IsPublished = request.IsPublished;
        await db.SaveChangesAsync(ct);
        return Category(category);
    }

    public async Task<KnowledgeMaterialDto> SaveMaterialAsync(int? id, KnowledgeMaterialRequest request, int userId, CancellationToken ct)
    {
        if (!await db.KnowledgeCategories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw new PortalNotFoundException("Категория не найдена.");
        var material = id is { } key ? await db.KnowledgeMaterials.FindAsync([key], ct)
            ?? throw new PortalNotFoundException("Материал не найден.") : new KnowledgeMaterial();
        if (id is null) db.KnowledgeMaterials.Add(material);
        material.CategoryId = request.CategoryId; material.Title = request.Title.Trim(); material.Summary = request.Summary.Trim();
        material.Body = request.Body.Trim(); material.Kind = request.Kind; material.Service = request.Service?.Trim() ?? string.Empty;
        material.Scenario = request.Scenario?.Trim() ?? string.Empty; material.Tags = request.Tags.Select(t => t.Trim()).Distinct().ToArray();
        material.ShortScript = request.Kind == "Script" ? request.ShortScript?.Trim() : null;
        material.LongScript = request.Kind == "Script" ? request.LongScript?.Trim() : null;
        material.SourceUrl = string.IsNullOrWhiteSpace(request.SourceUrl) ? null : request.SourceUrl.Trim();
        material.SortOrder = request.SortOrder; material.IsPublished = request.IsPublished;
        material.IsStartHere = request.IsStartHere; material.UpdatedByUserId = userId;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        if (material.IsPublished && await db.KnowledgeCategories.AnyAsync(c => c.Id == material.CategoryId && c.IsPublished, ct))
        {
            var partners = await db.Partners.Where(p => p.IsActive).Select(p => p.Id).ToArrayAsync(ct);
            foreach (var partnerId in partners) db.PartnerNotifications.Add(new()
            { PartnerId = partnerId, EventKey = $"material:{material.Id}:{Guid.NewGuid():N}", Kind = "Material", Title = "В базе знаний опубликован или обновлён материал", MaterialId = material.Id, CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return await GetAsync(material.Id, userId, true, ct);
    }

    public Task<int> SeedAsync(int? userId, CancellationToken ct) => KnowledgeSeed.ApplyAsync(db, userId, ct);
}
