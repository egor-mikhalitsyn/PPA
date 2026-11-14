using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Workspace;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.AmoCrm;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Workspace;

public sealed class WorkspaceService(PortalDbContext db, IAmoCrmService amo, OrganizationAmoOptions options,
    TimeProvider clock, ICurrentActor actor) : IWorkspaceService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private async Task<Partner> PartnerAsync(int id, CancellationToken ct) => await db.Partners.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new PortalNotFoundException("Партнёр не найден.");
    private async Task<AmoLeadDto[]> LeadsAsync(int partnerId, CancellationToken ct)
    {
        var partner = await PartnerAsync(partnerId, ct);
        var leads = await amo.GetPartnerLeadsAsync(new(partner.AmoPartnerIdentifier, partner.AmoTag), ct);
        var mappings = await db.StatusMappings.AsNoTracking().ToArrayAsync(ct);
        return leads.Where(l => (mappings.FirstOrDefault(m => m.AmoPipelineId == l.AmoPipelineId && m.AmoStatusId == l.AmoStatusId)
            ?? mappings.FirstOrDefault(m => m.AmoPipelineId == 0 && m.AmoStatusId == l.AmoStatusId))?.IsVisible != false).ToArray();
    }
    private async Task LeadAsync(int partnerId, long leadId, CancellationToken ct)
    {
        var p = await PartnerAsync(partnerId, ct);
        var lead = await amo.GetPartnerLeadByIdAsync(leadId, new(p.AmoPartnerIdentifier, p.AmoTag), ct);
        if (lead is null) throw new PortalNotFoundException("Сделка не найдена.");
        var mapping = await db.StatusMappings.AsNoTracking().Where(m => m.AmoStatusId == lead.AmoStatusId && (m.AmoPipelineId == lead.AmoPipelineId || m.AmoPipelineId == 0))
            .OrderByDescending(m => m.AmoPipelineId).FirstOrDefaultAsync(ct);
        if (mapping?.IsVisible == false) throw new PortalNotFoundException("Сделка не найдена.");
    }
    private void Audit(string action, int targetId, string type = "Partner") => db.AdminAudits.Add(new()
    { Action = action, TargetId = targetId, TargetType = type, ActorUserId = actor.UserId, OccurredAt = Now });
    private void Notify(int partnerId, string key, string kind, string title, long? leadId = null) => db.PartnerNotifications.Add(new()
    { PartnerId = partnerId, EventKey = key, Kind = kind, Title = title, LeadId = leadId, CreatedAt = Now });
    public async Task<ManagerDto?> ManagerAsync(int partnerId, CancellationToken ct)
    {
        await PartnerAsync(partnerId, ct);
        var m = await db.PartnerManagers.AsNoTracking().SingleOrDefaultAsync(m => m.PartnerId == partnerId, ct);
        return m is null ? null : new(m.Name, m.TelegramUrl, m.MaxUrl);
    }
    public async Task<ManagerDto> SaveManagerAsync(int partnerId, ManagerRequest request, CancellationToken ct)
    {
        await PartnerAsync(partnerId, ct);
        var m = await db.PartnerManagers.SingleOrDefaultAsync(m => m.PartnerId == partnerId, ct);
        if (m is null) { m = new() { PartnerId = partnerId }; db.PartnerManagers.Add(m); }
        m.Name = request.Name.Trim(); m.TelegramUrl = string.IsNullOrWhiteSpace(request.TelegramUrl) ? null : request.TelegramUrl.Trim();
        m.MaxUrl = string.IsNullOrWhiteSpace(request.MaxUrl) ? null : request.MaxUrl.Trim();
        Audit("Partner.ManagerUpdated", partnerId); await db.SaveChangesAsync(ct);
        return new(m.Name, m.TelegramUrl, m.MaxUrl);
    }
    private static QuestionDto Question(PartnerQuestion q) => new(q.Id, q.PartnerId, q.LeadId, q.Subject, q.Body, q.Answer, q.Status, q.CreatedAt, q.AnsweredAt);
    public async Task<QuestionDto[]> QuestionsAsync(int? partnerId, CancellationToken ct)
    {
        var questions = await db.PartnerQuestions.AsNoTracking().Where(q => partnerId == null || q.PartnerId == partnerId)
            .OrderByDescending(q => q.CreatedAt).Take(200).ToArrayAsync(ct);
        if (partnerId is { } pid && questions.Any(q => q.LeadId != null))
        { var ids = (await LeadsAsync(pid, ct)).Select(l => l.Id).ToHashSet(); questions = questions.Where(q => q.LeadId == null || ids.Contains(q.LeadId.Value)).ToArray(); }
        return questions.Select(Question).ToArray();
    }
    public async Task<QuestionDto> QuestionAsync(int partnerId, QuestionRequest request, CancellationToken ct)
    {
        await PartnerAsync(partnerId, ct);
        if (request.LeadId is { } leadId) await LeadAsync(partnerId, leadId, ct);
        var q = new PartnerQuestion { PartnerId = partnerId, LeadId = request.LeadId, Subject = request.Subject.Trim(), Body = request.Body.Trim() };
        db.PartnerQuestions.Add(q); await db.SaveChangesAsync(ct); return Question(q);
    }
    public async Task<QuestionDto> AnswerAsync(int id, AnswerRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({743902}, {id})", ct);
        var q = await db.PartnerQuestions.SingleOrDefaultAsync(q => q.Id == id, ct) ?? throw new PortalNotFoundException("Обращение не найдено.");
        q.Answer = request.Answer.Trim(); q.Status = request.Status; q.AnsweredAt = Now;
        Notify(q.PartnerId, "answer:" + Guid.NewGuid().ToString("N"), "Question", "Менеджер ответил на ваше обращение", q.LeadId);
        Audit("Question.Answered", q.Id, "Question"); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Question(q);
    }
    public async Task<TermsDto> AddTermsAsync(int partnerId, TermsRequest request, CancellationToken ct)
    {
        await PartnerAsync(partnerId, ct);
        if (request.EffectiveFrom == default || request.Percent != decimal.Round(request.Percent, 2)) throw new PortalConflictException("Укажите дату и процент с точностью до двух знаков.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock_shared({748203}, {db.CurrentOrganizationId})", ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({743903}, {partnerId})", ct);
        var service = request.Service.Trim();
        if (service != "" && !await db.ProgramOfferings.AnyAsync(o => o.Code == service, ct))
            throw new PortalConflictException("Сначала добавьте предложение в каталог программы.");
        if (await db.RewardTerms.AnyAsync(t => t.PartnerId == partnerId && t.Service == service && t.EffectiveFrom == request.EffectiveFrom, ct))
            throw new PortalConflictException("Условия на эту дату уже заданы. Создайте новую версию с другой датой.");
        var t = new RewardTerms { PartnerId = partnerId, Service = service, Calculation = request.Calculation, FixedAmount = request.FixedAmount,
            EffectiveFrom = request.EffectiveFrom, Model = request.Model, Percent = request.Percent, Description = request.Description.Trim() };
        db.RewardTerms.Add(t); Audit("Reward.TermsAdded", partnerId); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return RewardPolicy.Dto(t);
    }
    public async Task<FinanceDto> FinanceAsync(int partnerId, CancellationToken ct)
    {
        await PartnerAsync(partnerId, ct);
        var configured = options.Value.PaymentsConfigured && !options.Value.UseMock;
        var terms = await db.RewardTerms.AsNoTracking().Where(t => t.PartnerId == partnerId || t.PartnerId == null).OrderByDescending(t => t.EffectiveFrom).ToArrayAsync(ct);
        string? message = configured ? null : "Для начислений настройте поля подтверждённых оплат amoCRM. Сумма сделки не используется как оплата.";
        DateTime? syncedAt = null;
        // Never fall back to another partner's or stale CRM data on a failed ownership check.
        var leads = await LeadsAsync(partnerId, ct); var visibleIds = leads.Select(l => l.Id).ToHashSet();
        if (configured)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock_shared({748203}, {db.CurrentOrganizationId})", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({743903}, {partnerId})", ct);
            terms = await db.RewardTerms.AsNoTracking().Where(t => t.PartnerId == partnerId || t.PartnerId == null).OrderByDescending(t => t.EffectiveFrom).ToArrayAsync(ct);
            var existing = await db.RewardEntries.Where(r => r.PartnerId == partnerId).ToListAsync(ct);
            foreach (var lead in leads)
            foreach (var payment in (lead.Payments ?? []).OrderBy(p => p.PaidAt).ThenBy(p => p.ReceiptId, StringComparer.Ordinal))
            {
                var previous = existing.SingleOrDefault(r => r.LeadId == lead.Id && r.ReceiptId == payment.ReceiptId);
                if (previous != null)
                {
                    if (previous.CustomerPayment != payment.Amount || previous.CustomerPaidAt != payment.PaidAt)
                        message = "В amoCRM изменена ранее учтённая оплата. Требуется сверка администратором; начисление сохранено без изменения.";
                    continue;
                }
                var applicable = RewardPolicy.Select(terms, partnerId, lead.Service, payment.PaidAt);
                if (applicable is null) { message = "Для части оплат отсутствуют условия на дату оплаты. Администратору нужно добавить соответствующую версию."; continue; }
                if (applicable.Model == "OneTime" && existing.Any(r => r.LeadId == lead.Id)) continue;
                var entry = new RewardEntry { PartnerId = partnerId, LeadId = lead.Id, TermsId = applicable.Id, ReceiptId = payment.ReceiptId,
                    CustomerPayment = payment.Amount, CustomerPaidAt = payment.PaidAt, Percent = applicable.Percent, Calculation = applicable.Calculation,
                    Amount = RewardPolicy.Amount(applicable, payment.Amount) };
                db.RewardEntries.Add(entry); existing.Add(entry);
            }
            await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); syncedAt = Now;
        }
        var entries = (await db.RewardEntries.AsNoTracking().Where(r => r.PartnerId == partnerId).OrderByDescending(r => r.CustomerPaidAt).ToArrayAsync(ct))
            .Where(r => visibleIds.Contains(r.LeadId)).Select(r => new RewardDto(r.Id, r.LeadId, r.ReceiptId, r.CustomerPayment, r.CustomerPaidAt, r.Percent, r.Amount, r.Status, r.ApprovedAt, r.PaidAt, r.PayoutReference, r.Calculation)).ToArray();
        return new(terms.Select(RewardPolicy.Dto).ToArray(), entries, entries.Where(r => r.Status == "Accrued").Sum(r => r.Amount), entries.Where(r => r.Status == "Approved").Sum(r => r.Amount), entries.Where(r => r.Status == "Paid").Sum(r => r.Amount), configured, message, syncedAt);
    }
    public async Task TransitionRewardAsync(int partnerId, int id, RewardTransitionRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({743903}, {partnerId})", ct);
        var entry = await db.RewardEntries.SingleOrDefaultAsync(r => r.Id == id && r.PartnerId == partnerId, ct) ?? throw new PortalNotFoundException("Начисление не найдено.");
        await LeadAsync(partnerId, entry.LeadId, ct);
        if (entry.Status == request.Status) return;
        if (!(entry.Status == "Accrued" && request.Status == "Approved" || entry.Status == "Approved" && request.Status == "Paid"))
            throw new PortalConflictException("Сначала подтвердите начисление, затем отметьте выплату.");
        if (request.Status == "Paid" && string.IsNullOrWhiteSpace(request.PayoutReference)) throw new PortalConflictException("Укажите номер или основание выплаты.");
        entry.Status = request.Status;
        if (entry.Status == "Approved") entry.ApprovedAt = Now;
        else { entry.PaidAt = Now; entry.PayoutReference = request.PayoutReference!.Trim(); }
        Notify(partnerId, $"reward:{entry.Id}:{entry.Status}", "Reward", entry.Status == "Paid" ? "Партнёрское вознаграждение выплачено" : "Начисление вознаграждения подтверждено", entry.LeadId);
        Audit("Reward." + entry.Status, entry.Id, "Reward"); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
    }
    public async Task ObserveAsync(int partnerId, IReadOnlyCollection<AmoLeadDto> leads, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({743904}, {partnerId})", ct);
        var observations = (await db.LeadObservations.Where(o => o.PartnerId == partnerId).ToArrayAsync(ct)).ToDictionary(o => o.LeadId);
        foreach (var lead in leads)
        {
            var first = !observations.TryGetValue(lead.Id, out var observation);
            if (!first && observation!.SourceUpdatedAt > lead.UpdatedAt) continue;
            if (!first && observation!.PipelineId == lead.AmoPipelineId && observation.StatusId == lead.AmoStatusId) { observation.SourceUpdatedAt = lead.UpdatedAt; continue; }
            // A snapshot detects changes between observations; it cannot invent intermediate CRM transitions.
            var history = new LeadHistoryEvent { PartnerId = partnerId, LeadId = lead.Id, PipelineId = lead.AmoPipelineId, StatusId = lead.AmoStatusId,
                Kind = first ? "Observed" : "StatusChanged", ObservedAt = Now, SourceUpdatedAt = lead.UpdatedAt };
            db.LeadHistoryEvents.Add(history);
            if (first) { observation = new() { PartnerId = partnerId, LeadId = lead.Id }; db.LeadObservations.Add(observation); }
            observation!.PipelineId = lead.AmoPipelineId; observation.StatusId = lead.AmoStatusId; observation.ObservedAt = Now; observation.SourceUpdatedAt = lead.UpdatedAt;
            await db.SaveChangesAsync(ct);
            if (!first) db.PartnerNotifications.Add(new() { PartnerId = partnerId, EventKey = $"history:{history.Id}", Kind = "Lead", Title = "Изменился этап вашей сделки", LeadId = lead.Id, HistoryEventId = history.Id, CreatedAt = Now });
        }
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
    }
    public async Task<HistoryDto[]> HistoryAsync(int partnerId, long leadId, CancellationToken ct)
    {
        await LeadAsync(partnerId, leadId, ct);
        var mappings = await db.StatusMappings.AsNoTracking().ToArrayAsync(ct);
        return (await db.LeadHistoryEvents.AsNoTracking().Where(h => h.PartnerId == partnerId && h.LeadId == leadId).OrderByDescending(h => h.Id).Take(200).ToArrayAsync(ct))
            .Select(h => (Event: h, Mapping: mappings.FirstOrDefault(m => m.AmoPipelineId == h.PipelineId && m.AmoStatusId == h.StatusId) ?? mappings.FirstOrDefault(m => m.AmoPipelineId == 0 && m.AmoStatusId == h.StatusId)))
            .Where(x => x.Mapping?.IsVisible != false).Select(x => new HistoryDto(x.Event.Id, x.Event.Kind, x.Mapping?.PublicName ?? "В обработке", x.Event.ObservedAt, x.Event.SourceUpdatedAt)).ToArray();
    }
    public async Task<NotificationsDto> NotificationsAsync(int partnerId, CancellationToken ct)
    {
        var leadIds = (await LeadsAsync(partnerId, ct)).Select(l => l.Id).ToHashSet();
        var materials = await db.KnowledgeMaterials.Where(m => m.IsPublished && m.Category.IsPublished).Select(m => m.Id).ToArrayAsync(ct);
        var hiddenHistoryIds = await db.LeadHistoryEvents.Where(h => h.PartnerId == partnerId && db.StatusMappings.Any(m => m.AmoStatusId == h.StatusId && m.AmoPipelineId == h.PipelineId && !m.IsVisible
            || m.AmoPipelineId == 0 && m.AmoStatusId == h.StatusId && !m.IsVisible && !db.StatusMappings.Any(s => s.AmoPipelineId == h.PipelineId && s.AmoStatusId == h.StatusId)))
            .Select(h => h.Id).ToArrayAsync(ct);
        var all = (await db.PartnerNotifications.AsNoTracking().Where(n => n.PartnerId == partnerId).OrderByDescending(n => n.Id).ToArrayAsync(ct))
            .Where(n => (n.LeadId is null || leadIds.Contains(n.LeadId.Value)) && (n.MaterialId is null || materials.Contains(n.MaterialId.Value))
                && (n.HistoryEventId is null || !hiddenHistoryIds.Contains(n.HistoryEventId.Value))).ToArray();
        return new(all.Take(100).Select(n => new NotificationDto(n.Id, n.Title, n.Kind == "Reward" ? "/rewards" : n.Kind == "Question" ? "/manager" : n.MaterialId is { } material ? $"/knowledge/{material}" : $"/leads/{n.LeadId}", n.CreatedAt, n.ReadAt)).ToArray(), all.Count(n => n.ReadAt == null));
    }
    public async Task ReadNotificationAsync(int partnerId, long id, CancellationToken ct)
    {
        var notification = await db.PartnerNotifications.SingleOrDefaultAsync(n => n.Id == id && n.PartnerId == partnerId, ct) ?? throw new PortalNotFoundException("Уведомление не найдено.");
        notification.ReadAt ??= Now; await db.SaveChangesAsync(ct);
    }
    public async Task<ProgressDto[]> ProgressAsync(int userId, CancellationToken ct) =>
        await db.KnowledgeProgress.Where(p => p.UserId == userId).Join(db.KnowledgeMaterials.Where(m => m.IsPublished && m.Category.IsPublished), p => p.MaterialId, m => m.Id,
            (p, m) => new ProgressDto(p.MaterialId, p.ReadAt, p.MaterialUpdatedAt == m.UpdatedAt)).ToArrayAsync(ct);
    public async Task MarkReadAsync(int userId, int materialId, bool read, CancellationToken ct)
    {
        var material = await db.KnowledgeMaterials.AsNoTracking().SingleOrDefaultAsync(m => m.Id == materialId && m.IsPublished && m.Category.IsPublished, ct) ?? throw new PortalNotFoundException("Материал не найден.");
        if (read) await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"KnowledgeProgress\" (\"OrganizationId\", \"UserId\", \"MaterialId\", \"MaterialUpdatedAt\", \"ReadAt\") VALUES ({db.CurrentOrganizationId}, {userId}, {materialId}, {material.UpdatedAt}, {Now}) ON CONFLICT (\"UserId\", \"MaterialId\") DO UPDATE SET \"MaterialUpdatedAt\" = EXCLUDED.\"MaterialUpdatedAt\", \"ReadAt\" = EXCLUDED.\"ReadAt\" WHERE \"KnowledgeProgress\".\"OrganizationId\" = {db.CurrentOrganizationId}", ct);
        else await db.KnowledgeProgress.Where(p => p.UserId == userId && p.MaterialId == materialId).ExecuteDeleteAsync(ct);
    }
    private static ResourceDto Resource(ClientResource r) => new(r.Id, r.ShareKey, r.Title, r.Summary, r.Body, r.Service, r.SourceUrl, r.IsPublished, r.UpdatedAt);
    public async Task<ResourceDto[]> ResourcesAsync(bool admin, CancellationToken ct) =>
        (await db.ClientResources.AsNoTracking().Where(r => admin || r.IsPublished).OrderBy(r => r.Service).ThenBy(r => r.Id).ToArrayAsync(ct)).Select(Resource).ToArray();
    public async Task<ResourceDto> ResourceAsync(string key, CancellationToken ct) => Resource(await db.ClientResources.AsNoTracking().SingleOrDefaultAsync(r => r.ShareKey == key && r.IsPublished, ct)
        ?? throw new PortalNotFoundException("Материал не найден или снят с публикации."));
    public async Task<ResourceDto> SaveResourceAsync(int? id, ResourceRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var r = id is { } rid ? await db.ClientResources.FindAsync([rid], ct) ?? throw new PortalNotFoundException("Материал не найден.") : new ClientResource();
        if (id is null) db.ClientResources.Add(r);
        r.Title = request.Title.Trim(); r.Summary = request.Summary.Trim(); r.Body = request.Body.Trim(); r.Service = request.Service.Trim();
        r.SourceUrl = string.IsNullOrWhiteSpace(request.SourceUrl) ? null : request.SourceUrl.Trim(); r.IsPublished = request.IsPublished;
        await db.SaveChangesAsync(ct); Audit("Resource.Saved", r.Id, "Resource"); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Resource(r);
    }
}

