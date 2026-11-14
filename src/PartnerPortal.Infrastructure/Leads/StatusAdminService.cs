using Microsoft.EntityFrameworkCore;
using Npgsql;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Leads;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Leads;

public sealed class StatusAdminService(PortalDbContext db, ICurrentActor actor, TimeProvider clock) : IStatusAdminService
{
    private static StatusDto Dto(StatusMapping s) => new(s.Id, s.AmoPipelineId, s.AmoStatusId, s.PublicName, s.IsVisible, s.SortOrder, s.Category);
    public async Task<StatusDto[]> ListAsync(CancellationToken ct) =>
        (await db.StatusMappings.AsNoTracking().OrderBy(s => s.AmoPipelineId).ThenBy(s => s.SortOrder).ThenBy(s => s.Id).ToArrayAsync(ct)).Select(Dto).ToArray();
    public async Task<StatusDto> SaveAsync(int? id, StatusRequest request, CancellationToken ct)
    {
        if (await db.StatusMappings.AnyAsync(s => s.AmoPipelineId == request.AmoPipelineId && s.AmoStatusId == request.AmoStatusId && s.Id != id, ct))
            throw new PortalConflictException("Этот этап воронки уже настроен.");
        var status = id is { } key ? await db.StatusMappings.FindAsync([key], ct)
            ?? throw new PortalNotFoundException("Статус не найден.") : new StatusMapping();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (id is null) db.StatusMappings.Add(status);
        status.AmoPipelineId = request.AmoPipelineId; status.AmoStatusId = request.AmoStatusId;
        status.PublicName = request.PublicName.Trim(); status.IsVisible = request.IsVisible;
        status.SortOrder = request.SortOrder; status.Category = request.Category;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new PortalConflictException("Этот этап воронки уже настроен."); }
        db.AdminAudits.Add(new AdminAudit { ActorUserId = actor.UserId, Action = id is null ? "Создание статуса" : "Изменение статуса",
            TargetType = "Status", TargetId = status.Id, OccurredAt = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Dto(status);
    }
    public async Task<PagedResult<AuditDto>> AuditAsync(PartnerListQuery query, CancellationToken ct)
    {
        var records = db.AdminAudits.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search)) { var search = query.Search.Trim().ToLowerInvariant(); records = records.Where(a => a.Action.ToLower().Contains(search)); }
        var total = await records.CountAsync(ct); var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= total) return new([], total, query.Page, query.PageSize);
        var items = await records.OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.Id).Skip((int)offset).Take(query.PageSize)
            .Select(a => new AuditDto(a.Id, db.Users.Where(u => u.Id == a.ActorUserId).Select(u => u.Login).FirstOrDefault(), a.Action, a.TargetType, a.TargetId, a.OccurredAt)).ToArrayAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
}
