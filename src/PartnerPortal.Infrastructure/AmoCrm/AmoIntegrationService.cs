using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Errors;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class AmoDiagnostics
{
    private sealed class State
    {
        public DateTime? Success;
        public string? Error;
    }
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, State> states = new();
    public (DateTime? Success, string? Error) Read(int organizationId)
    { var state = states.GetOrAdd(organizationId, _ => new()); lock (state) return (state.Success, state.Error); }
    public void Success(int organizationId, DateTime time)
    { var state = states.GetOrAdd(organizationId, _ => new()); lock (state) { state.Success = time; state.Error = null; } }
    public void Failure(int organizationId)
    { var state = states.GetOrAdd(organizationId, _ => new()); lock (state) state.Error = "Не удалось обновить данные amoCRM. Проверьте подключение."; }
    public void Clear(int organizationId) => states.TryRemove(organizationId, out _);

}

public sealed class AmoIntegrationService(IHttpClientFactory clients, PortalDbContext db, OrganizationAmoOptions configured,
    TimeProvider clock, AmoDiagnostics diagnostics) : IAmoIntegrationService
{
    private AmoCrmOptions Options => configured.Value;
    private HttpClient Client() => clients.CreateClient("amoCRM");
    private Uri Url(string path) => new(new Uri(Options.BaseUrl.TrimEnd('/') + "/"), path);
    private void RequireReal()
    { if (Options.UseMock || !Options.ConnectionConfigured) throw new PortalUnavailableException("Настройте реальное подключение amoCRM на сервере."); }
    public async Task<AmoIntegrationDto> StatusAsync(CancellationToken ct)
    {
        var token = await db.AmoCrmTokens.AsNoTracking().Where(t => t.Id == 1).Select(t => new { t.ExpiresAt }).SingleOrDefaultAsync(ct);
        var state = diagnostics.Read(db.CurrentOrganizationId);
        return new(Options.UseMock, Options.ConnectionConfigured, !Options.UseMock && token != null, Options.ConnectionConfigured ? Options.BaseUrl : null,
            token?.ExpiresAt, state.Success, state.Error, Options.PaymentsConfigured, Options.PartnerFieldId, Options.ServiceFieldId);
    }
    public async Task ConnectAsync(string code, CancellationToken ct)
    {
        RequireReal();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({747801}, {db.CurrentOrganizationId})", ct);
        await ExchangeAsync(new { client_id = Options.ClientId, client_secret = Options.ClientSecret, grant_type = "authorization_code", code, redirect_uri = Options.RedirectUri }, ct);
        await transaction.CommitAsync(ct);
    }
    private async Task ExchangeAsync(object payload, CancellationToken ct)
    {
        try
        {
            using var client = Client();
            using var response = await client.PostAsJsonAsync(Url("oauth2/access_token"), payload, ct);
            if (!response.IsSuccessStatusCode) throw new PortalUnavailableException("amoCRM не приняла код или токен. Получите новый код авторизации и подключите аккаунт повторно.");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = json.RootElement;
            var access = root.GetProperty("access_token").GetString(); var refresh = root.GetProperty("refresh_token").GetString();
            var seconds = root.GetProperty("expires_in").GetInt32();
            if (string.IsNullOrWhiteSpace(access) || string.IsNullOrWhiteSpace(refresh) || seconds <= 0 || seconds > 31536000) throw new JsonException();
            var token = await db.AmoCrmTokens.SingleOrDefaultAsync(t => t.Id == 1, ct);
            if (token is null) { token = new() { Id = 1 }; db.AmoCrmTokens.Add(token); }
            token.AccessToken = access; token.RefreshToken = refresh; token.ExpiresAt = clock.GetUtcNow().AddSeconds(seconds).UtcDateTime;
            await db.SaveChangesAsync(ct);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException || e is TaskCanceledException && !ct.IsCancellationRequested)
        { diagnostics.Failure(db.CurrentOrganizationId); throw new PortalUnavailableException("Не удалось получить токены amoCRM. Проверьте настройки подключения."); }
    }
    private async Task<string> TokenAsync(string? rejected, CancellationToken ct)
    {
        var token = await db.AmoCrmTokens.AsNoTracking().SingleOrDefaultAsync(t => t.Id == 1, ct)
            ?? throw new PortalUnavailableException("Аккаунт amoCRM ещё не подключён. Обратитесь к администратору.");
        if (token.ExpiresAt > clock.GetUtcNow().AddMinutes(2).UtcDateTime && (rejected is null || token.AccessToken != rejected)) return token.AccessToken;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({747801}, {db.CurrentOrganizationId})", ct);
        token = await db.AmoCrmTokens.SingleAsync(t => t.Id == 1, ct);
        await db.Entry(token).ReloadAsync(ct);
        if (token.ExpiresAt <= clock.GetUtcNow().AddMinutes(2).UtcDateTime || rejected == token.AccessToken)
            await ExchangeAsync(new { client_id = Options.ClientId, client_secret = Options.ClientSecret, grant_type = "refresh_token", refresh_token = token.RefreshToken, redirect_uri = Options.RedirectUri }, ct);
        await transaction.CommitAsync(ct); return token.AccessToken;
    }
    public async Task<JsonDocument?> GetAsync(string path, CancellationToken ct)
    {
        RequireReal();
        try
        {
            var token = await TokenAsync(null, ct); var refreshed = false;
            for (var attempt = 0; attempt < 4; attempt++)
            {
                using var client = Client(); using var request = new HttpRequestMessage(HttpMethod.Get, Url(path));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await client.SendAsync(request, ct);
                if (response.StatusCode == HttpStatusCode.Unauthorized && !refreshed)
                { token = await TokenAsync(token, ct); refreshed = true; continue; }
                if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && attempt < 3)
                { await Task.Delay(TimeSpan.FromMilliseconds(400 * (attempt + 1)), ct); continue; }
                if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound) return null;
                if (!response.IsSuccessStatusCode) throw new PortalUnavailableException("amoCRM временно недоступна или доступ к аккаунту отозван. Повторите запрос либо обратитесь к администратору.");
                var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                diagnostics.Success(db.CurrentOrganizationId, clock.GetUtcNow().UtcDateTime); return document;
            }
            throw new PortalUnavailableException("Не удалось обновить данные amoCRM. Повторите запрос.");
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || e is TaskCanceledException && !ct.IsCancellationRequested)
        { diagnostics.Failure(db.CurrentOrganizationId); throw new PortalUnavailableException("Не удалось обновить данные amoCRM. Повторите запрос."); }
        catch (PortalUnavailableException) { diagnostics.Failure(db.CurrentOrganizationId); throw; }
    }
    public async Task CheckAsync(CancellationToken ct)
    { using var account = await GetAsync("api/v4/account", ct); if (account is null) throw new PortalUnavailableException("Аккаунт amoCRM не найден."); }
    public async Task<AmoFieldDto[]> FieldsAsync(CancellationToken ct)
    {
        var fields = new List<AmoFieldDto>();
        for (var page = 1; page <= Options.MaxPages; page++)
        {
            using var json = await GetAsync($"api/v4/leads/custom_fields?limit=250&page={page}", ct);
            if (json is null) return fields.ToArray();
            var root = json.RootElement;
            if (!root.TryGetProperty("_embedded", out var embedded) || !embedded.TryGetProperty("custom_fields", out var items)) throw new PortalUnavailableException("amoCRM вернула некорректный список полей.");
            fields.AddRange(items.EnumerateArray().Select(f => new AmoFieldDto(f.GetProperty("id").GetInt64(), f.GetProperty("name").GetString() ?? "", f.GetProperty("type").GetString() ?? "")));
            if (items.GetArrayLength() < 250) return fields.ToArray();
        }
        throw new PortalUnavailableException("Превышен лимит страниц списка полей amoCRM.");
    }
}
