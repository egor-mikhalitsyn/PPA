using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Errors;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class RealAmoCrmService(AmoIntegrationService integration, OrganizationAmoOptions configured,
    IPartnerLeadMatcher matcher, PortalDbContext db, TimeProvider clock) : IAmoCrmService
{
    private AmoCrmOptions Options => configured.Value;
    private static string? Value(JsonElement value) => value.ValueKind switch { JsonValueKind.String => value.GetString(), JsonValueKind.Number => value.GetRawText(), _ => null };
    private static string[] Field(JsonElement lead, long id)
    {
        if (id <= 0 || !lead.TryGetProperty("custom_fields_values", out var fields) || fields.ValueKind != JsonValueKind.Array) return [];
        return fields.EnumerateArray().Where(f => f.GetProperty("field_id").GetInt64() == id).SelectMany(f => f.GetProperty("values").EnumerateArray())
            .Select(v => v.TryGetProperty("value", out var value) ? Value(value) : null).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!).ToArray();
    }
    private async Task<bool> OwnsAsync(JsonElement lead, AmoPartnerReference partner, CancellationToken ct)
    {
        if (lead.TryGetProperty("is_deleted", out var deleted) && deleted.ValueKind == JsonValueKind.True) return false;
        var tags = lead.TryGetProperty("_embedded", out var embedded) && embedded.TryGetProperty("tags", out var values)
            ? values.EnumerateArray().Select(t => t.GetProperty("name").GetString() ?? "").ToArray() : [];
        if (Options.IdentificationMode == PartnerIdentificationMode.Tag)
        {
            // A lead marked for multiple local partners is ambiguous and must not be shared with either.
            var ownedTags = await db.Partners.Where(p => p.AmoTag != null && tags.Contains(p.AmoTag)).Select(p => p.AmoTag).ToArrayAsync(ct);
            if (ownedTags.Distinct(StringComparer.Ordinal).Count() != 1) return false;
        }
        return matcher.BelongsToPartner(new(Field(lead, Options.PartnerFieldId), tags), partner);
    }
    private AmoLeadDto Parse(JsonElement lead)
    {
        try
        {
            var id = lead.GetProperty("id").GetInt64();
            return new(id, Field(lead, Options.CustomerNameFieldId).SingleOrDefault() ?? lead.GetProperty("name").GetString() ?? "Без названия",
                Field(lead, Options.ServiceFieldId).SingleOrDefault(), lead.GetProperty("status_id").GetInt64(),
                lead.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Number ? price.GetDecimal() : null,
                DateTimeOffset.FromUnixTimeSeconds(lead.GetProperty("created_at").GetInt64()).UtcDateTime,
                DateTimeOffset.FromUnixTimeSeconds(lead.GetProperty("updated_at").GetInt64()).UtcDateTime,
                lead.GetProperty("pipeline_id").GetInt64(), Payments(lead));
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException)
        { throw new PortalUnavailableException("Проверьте структуру сделки и сопоставление полей amoCRM."); }
    }
    private AmoPaymentDto[] Payments(JsonElement lead)
    {
        if (!Options.PaymentsConfigured) return [];
        var list = new List<AmoPaymentDto>();
        if (Options.PaymentRecordsFieldId > 0)
        {
            var text = Field(lead, Options.PaymentRecordsFieldId).SingleOrDefault();
            if (string.IsNullOrWhiteSpace(text)) return [];
            using var json = JsonDocument.Parse(text);
            foreach (var receipt in json.RootElement.EnumerateArray())
                list.Add(new(receipt.GetProperty("id").GetString() ?? "", receipt.GetProperty("amount").GetDecimal(), receipt.GetProperty("paidAt").GetDateTimeOffset().UtcDateTime));
        }
        else
        {
            var amount = Field(lead, Options.PaymentAmountFieldId).SingleOrDefault();
            var date = Field(lead, Options.PaymentDateFieldId).SingleOrDefault(); var reference = Field(lead, Options.PaymentReferenceFieldId).SingleOrDefault();
            if (amount is null && date is null && reference is null) return [];
            if (!decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedAmount) || !long.TryParse(date, out var timestamp) || reference is null) throw new JsonException();
            list.Add(new(reference, parsedAmount, DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime));
        }
        if (list.Count > 1000 || list.Any(p => string.IsNullOrWhiteSpace(p.ReceiptId) || p.ReceiptId.Length > 200 || p.Amount <= 0 || p.Amount > 9999999999999999m
            || decimal.Round(p.Amount, 2) != p.Amount || p.PaidAt > clock.GetUtcNow().UtcDateTime) || list.Select(p => p.ReceiptId).Distinct(StringComparer.Ordinal).Count() != list.Count)
            throw new JsonException();
        return list.ToArray();
    }
    public async Task<IReadOnlyCollection<AmoLeadDto>> GetPartnerLeadsAsync(AmoPartnerReference partner, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(partner.Identifier)) throw new ArgumentException("Partner identifier is required.", nameof(partner));
        var result = new Dictionary<long, AmoLeadDto>();
        var filter = Options.IdentificationMode == PartnerIdentificationMode.CustomField
            ? $"&filter[custom_fields_values][{Options.PartnerFieldId}][]={Uri.EscapeDataString(partner.Identifier)}" : "";
        for (var page = 1; page <= Options.MaxPages; page++)
        {
            using var json = await integration.GetAsync($"api/v4/leads?limit=250&page={page}&order[id]=asc{filter}", ct);
            if (json is null) return result.Values.OrderByDescending(l => l.CreatedAt).ToArray();
            if (!json.RootElement.TryGetProperty("_embedded", out var embedded) || !embedded.TryGetProperty("leads", out var items)) throw new PortalUnavailableException("amoCRM вернула некорректный список сделок.");
            foreach (var lead in items.EnumerateArray()) if (await OwnsAsync(lead, partner, ct)) { var parsed = Parse(lead); result[parsed.Id] = parsed; }
            if (items.GetArrayLength() < 250) return result.Values.OrderByDescending(l => l.CreatedAt).ToArray();
        }
        throw new PortalUnavailableException("Выборка amoCRM превышает лимит страниц. Уточните фильтр интеграции.");
    }
    public async Task<AmoLeadDto?> GetPartnerLeadByIdAsync(long leadId, AmoPartnerReference partner, CancellationToken ct)
    {
        using var json = await integration.GetAsync($"api/v4/leads/{leadId}", ct);
        return json != null && await OwnsAsync(json.RootElement, partner, ct) ? Parse(json.RootElement) : null;
    }
    public async Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(CancellationToken ct)
    {
        using var json = await integration.GetAsync("api/v4/leads/pipelines?limit=250", ct);
        if (json is null) return [];
        return json.RootElement.GetProperty("_embedded").GetProperty("pipelines").EnumerateArray()
            .SelectMany(p => p.GetProperty("_embedded").GetProperty("statuses").EnumerateArray())
            .Select(s => new AmoStatusDto(s.GetProperty("id").GetInt64(), s.GetProperty("name").GetString() ?? "")).Distinct().ToArray();
    }
}
