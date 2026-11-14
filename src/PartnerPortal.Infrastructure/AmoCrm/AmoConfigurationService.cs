using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class AmoConfigurationService(PortalDbContext db, OrganizationAmoOptions options, AmoDiagnostics diagnostics,
    ICurrentActor actor, TimeProvider clock) : IAmoConfigurationService
{
    public Task<AmoConfigurationDto> GetAsync(CancellationToken ct)
    {
        var o = options.Value;
        return Task.FromResult(new AmoConfigurationDto(o.UseMock, o.IdentificationMode.ToString(), o.BaseUrl, o.ClientId,
            !string.IsNullOrEmpty(o.ClientSecret), o.RedirectUri, o.PartnerFieldId, o.ServiceFieldId, o.CustomerNameFieldId,
            o.PaymentRecordsFieldId, o.PaymentAmountFieldId, o.PaymentDateFieldId, o.PaymentReferenceFieldId, o.PollIntervalSeconds));
    }
    public async Task SaveAsync(AmoConfigurationRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({747801}, {db.CurrentOrganizationId})", ct);
        options.Reset(); var previous = options.Value;
        var next = new AmoCrmOptions { UseMock = request.UseMock, IdentificationMode = Enum.Parse<PartnerIdentificationMode>(request.IdentificationMode),
            BaseUrl = request.BaseUrl.Trim().TrimEnd('/'), ClientId = request.ClientId.Trim(),
            ClientSecret = string.IsNullOrEmpty(request.ClientSecret) ? previous.ClientSecret : request.ClientSecret,
            RedirectUri = request.RedirectUri.Trim(), PartnerFieldId = request.PartnerFieldId, ServiceFieldId = request.ServiceFieldId,
            CustomerNameFieldId = request.CustomerNameFieldId, PaymentRecordsFieldId = request.PaymentRecordsFieldId,
            PaymentAmountFieldId = request.PaymentAmountFieldId, PaymentDateFieldId = request.PaymentDateFieldId,
            PaymentReferenceFieldId = request.PaymentReferenceFieldId, PollIntervalSeconds = request.PollIntervalSeconds };
        if (!next.UseMock && (!next.ConnectionConfigured || next.IdentificationMode == PartnerIdentificationMode.CustomField && next.PartnerFieldId <= 0))
            throw new PortalConflictException("Заполните HTTPS-адрес аккаунта amoCRM, Client ID, секрет, Redirect URI и поле привязки партнёра.");
        if (next.PaymentRecordsFieldId > 0 && (next.PaymentAmountFieldId > 0 || next.PaymentDateFieldId > 0 || next.PaymentReferenceFieldId > 0)
            || (next.PaymentAmountFieldId > 0 || next.PaymentDateFieldId > 0 || next.PaymentReferenceFieldId > 0) && !(next.PaymentAmountFieldId > 0 && next.PaymentDateFieldId > 0 && next.PaymentReferenceFieldId > 0))
            throw new PortalConflictException("Выберите список оплат или заполните все три отдельных поля оплаты.");
        var record = await db.OrganizationCrmConnections.SingleOrDefaultAsync(c => c.Id == 1, ct);
        if (!string.IsNullOrEmpty(previous.BaseUrl) && previous.BaseUrl.TrimEnd('/') != next.BaseUrl &&
            (await db.RewardEntries.AnyAsync(ct) || await db.LeadObservations.AnyAsync(ct)))
            throw new PortalConflictException("В этой программе уже есть история сделок или начисления. Для другого аккаунта CRM создайте отдельную компанию, чтобы не смешивать данные.");
        if (record is null) { record = new() { Id = 1 }; db.OrganizationCrmConnections.Add(record); }
        record.SettingsJson = JsonSerializer.Serialize(next);
        if (previous.BaseUrl.TrimEnd('/') != next.BaseUrl || previous.ClientId != next.ClientId || previous.ClientSecret != next.ClientSecret || previous.RedirectUri != next.RedirectUri || previous.UseMock != next.UseMock)
            await db.AmoCrmTokens.ExecuteDeleteAsync(ct);
        db.AdminAudits.Add(new() { Action = "Integration.ConfigurationUpdated", ActorUserId = actor.UserId, TargetType = "Organization", TargetId = db.CurrentOrganizationId, OccurredAt = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); options.Reset(); diagnostics.Clear(db.CurrentOrganizationId);
    }
}
