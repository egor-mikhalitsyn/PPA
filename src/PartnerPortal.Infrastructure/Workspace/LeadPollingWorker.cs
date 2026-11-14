using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PartnerPortal.Application.AmoCrm;
using PartnerPortal.Application.Workspace;
using PartnerPortal.Infrastructure.AmoCrm;
using PartnerPortal.Infrastructure.Organizations;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Workspace;

// Polling also reconciles missed CRM changes. No unauthenticated webhook is trusted as financial evidence.
public sealed class LeadPollingWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<LeadPollingWorker> logger) : BackgroundService
{
    private readonly Dictionary<int, DateTimeOffset> nextPoll = [];
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await PollAsync(stoppingToken);
    }
    public async Task PollAsync(CancellationToken ct)
    {
        int[] organizations;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            organizations = await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Organizations.AsNoTracking().Where(o => o.IsActive).Select(o => o.Id).ToArrayAsync(ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested) { logger.LogWarning("CRM polling could not read organizations"); return; }
        foreach (var organizationId in organizations)
        {
            try
            {
                await using var companyScope = scopes.CreateAsyncScope();
                companyScope.ServiceProvider.GetRequiredService<OrganizationContext>().Select(organizationId);
                var options = companyScope.ServiceProvider.GetRequiredService<OrganizationAmoOptions>().Value;
                if (options.UseMock) continue;
                if (!nextPoll.TryGetValue(organizationId, out var next))
                { nextPoll[organizationId] = clock.GetUtcNow().AddSeconds(options.PollIntervalSeconds); continue; }
                if (clock.GetUtcNow() < next) continue;
                nextPoll[organizationId] = clock.GetUtcNow().AddSeconds(options.PollIntervalSeconds);
                var partners = await companyScope.ServiceProvider.GetRequiredService<PortalDbContext>().Partners.Where(p => p.IsActive).Select(p => p.Id).ToArrayAsync(ct);
                foreach (var partnerId in partners)
                {
                    try
                    {
                    await using var scope = scopes.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                    scope.ServiceProvider.GetRequiredService<OrganizationContext>().Select(organizationId);
                    var partner = await db.Partners.AsNoTracking().SingleAsync(p => p.Id == partnerId, ct);
                    var leads = await scope.ServiceProvider.GetRequiredService<IAmoCrmService>().GetPartnerLeadsAsync(new(partner.AmoPartnerIdentifier, partner.AmoTag), ct);
                    var mappings = await db.StatusMappings.AsNoTracking().ToArrayAsync(ct);
                    await scope.ServiceProvider.GetRequiredService<IWorkspaceService>().ObserveAsync(partnerId, leads.Where(l =>
                        (mappings.FirstOrDefault(m => m.AmoPipelineId == l.AmoPipelineId && m.AmoStatusId == l.AmoStatusId) ?? mappings.FirstOrDefault(m => m.AmoPipelineId == 0 && m.AmoStatusId == l.AmoStatusId))?.IsVisible != false).ToArray(), ct);
                    if (options.PaymentsConfigured) await scope.ServiceProvider.GetRequiredService<IWorkspaceService>().FinanceAsync(partnerId, ct);
                    }
                    catch (Exception) when (!ct.IsCancellationRequested) { logger.LogWarning("CRM polling failed for organization {OrganizationId}, partner {PartnerId}", organizationId, partnerId); }
                }
            }
            catch (Exception) when (!ct.IsCancellationRequested) { logger.LogWarning("CRM polling failed for organization {OrganizationId}", organizationId); }
        }
    }
}
