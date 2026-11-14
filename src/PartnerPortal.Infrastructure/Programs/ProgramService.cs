using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Programs;
using PartnerPortal.Application.Workspace;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Programs;

public sealed class ProgramService(PortalDbContext db, TimeProvider clock, ICurrentActor actor) : IProgramService
{
    private void Audit(string action, int id, string type) => db.AdminAudits.Add(new()
    { Action = action, TargetId = id, TargetType = type, ActorUserId = actor.UserId, OccurredAt = clock.GetUtcNow().UtcDateTime });
    private static ProgramSettingsDto Dto(ProgramSettings s) => new(s.Name, s.CompanyName, s.Description, s.WebsiteUrl, s.SupportUrl, s.PrimaryColor);
    private static OfferingDto Dto(ProgramOffering s) => new(s.Id, s.Code, s.Name, s.Description, s.Audience, s.Questions, s.SortOrder, s.IsActive);
    public async Task<ProgramSettingsDto> SettingsAsync(CancellationToken ct) =>
        Dto(await db.ProgramSettings.AsNoTracking().SingleOrDefaultAsync(s => s.Id == 1, ct) ?? new ProgramSettings());
    public async Task<ProgramSettingsDto> SaveSettingsAsync(ProgramSettingsRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({748201}, {db.CurrentOrganizationId})", ct);
        var s = await db.ProgramSettings.SingleOrDefaultAsync(s => s.Id == 1, ct);
        if (s is null) { s = new() { Id = 1 }; db.ProgramSettings.Add(s); }
        s.Name = request.Name.Trim(); s.CompanyName = request.CompanyName.Trim(); s.Description = request.Description.Trim();
        s.WebsiteUrl = Clean(request.WebsiteUrl); s.SupportUrl = Clean(request.SupportUrl); s.PrimaryColor = request.PrimaryColor.ToLowerInvariant();
        Audit("Program.SettingsUpdated", 1, "Program"); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Dto(s);
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    public async Task<OfferingDto[]> OfferingsAsync(bool admin, CancellationToken ct) =>
        (await db.ProgramOfferings.AsNoTracking().Where(o => admin || o.IsActive).OrderBy(o => o.SortOrder).ThenBy(o => o.Id).ToArrayAsync(ct)).Select(Dto).ToArray();
    public async Task<OfferingDto> SaveOfferingAsync(int? id, OfferingRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({748202}, {db.CurrentOrganizationId})", ct);
        var code = request.Code.Trim();
        if (await db.ProgramOfferings.AnyAsync(o => o.Id != id && o.Code.ToLower() == code.ToLower(), ct))
            throw new PortalConflictException("Предложение с таким значением CRM уже существует.");
        var o = id is { } key ? await db.ProgramOfferings.SingleOrDefaultAsync(o => o.Id == key, ct) ?? throw new PortalNotFoundException("Предложение не найдено.") : new ProgramOffering { Code = code };
        if (id.HasValue && o.Code != code) throw new PortalConflictException("Значение CRM закреплено за предложением. Для другого значения создайте новое предложение.");
        if (id is null) db.ProgramOfferings.Add(o);
        o.Name = request.Name.Trim(); o.Description = request.Description.Trim(); o.Audience = request.Audience.Trim();
        o.Questions = request.Questions.Select(q => q.Trim()).Distinct().ToArray(); o.SortOrder = request.SortOrder; o.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct); Audit("Program.OfferingSaved", o.Id, "Offering"); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Dto(o);
    }
    public async Task<TermsDto[]> DefaultTermsAsync(CancellationToken ct) =>
        (await db.RewardTerms.AsNoTracking().Where(t => t.PartnerId == null).OrderByDescending(t => t.EffectiveFrom).ThenBy(t => t.Service).ToArrayAsync(ct)).Select(RewardPolicy.Dto).ToArray();
    public async Task<TermsDto> AddDefaultTermsAsync(TermsRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({748203}, {db.CurrentOrganizationId})", ct);
        var service = request.Service.Trim();
        if (service != "" && !await db.ProgramOfferings.AnyAsync(o => o.Code == service, ct))
            throw new PortalConflictException("Сначала добавьте предложение в каталог программы.");
        if (await db.RewardTerms.AnyAsync(t => t.PartnerId == null && t.Service == service && t.EffectiveFrom == request.EffectiveFrom, ct))
            throw new PortalConflictException("Условия для этого предложения и даты уже заданы. Создайте версию с другой датой.");
        var rule = new RewardTerms { PartnerId = null, Service = service, EffectiveFrom = request.EffectiveFrom, Model = request.Model,
            Calculation = request.Calculation, Percent = request.Percent, FixedAmount = request.FixedAmount, Description = request.Description.Trim() };
        db.RewardTerms.Add(rule); await db.SaveChangesAsync(ct); Audit("Program.RewardRuleAdded", rule.Id, "RewardTerms");
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return RewardPolicy.Dto(rule);
    }
}
