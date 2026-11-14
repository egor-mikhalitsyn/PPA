using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PartnerPortal.Application.Security;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Infrastructure.Authentication;
using PartnerPortal.Infrastructure.Persistence;
using PartnerPortal.Infrastructure.Security;
using PartnerPortal.Application.Partners;
using PartnerPortal.Infrastructure.Partners;
using PartnerPortal.Infrastructure.AmoCrm;

namespace PartnerPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var connection = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured.");

        services.AddDbContext<PortalDbContext>(options => options.UseNpgsql(connection,
            postgres => postgres.CommandTimeout(15)));
        services.AddScoped<Organizations.OrganizationContext>();
        services.AddScoped<PartnerPortal.Application.Organizations.IOrganizationContext>(p => p.GetRequiredService<Organizations.OrganizationContext>());
        services.AddScoped<PartnerPortal.Application.Organizations.IOrganizationService, Organizations.OrganizationService>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton<IUserPasswordService, UserPasswordService>();
        services.AddScoped<IUserAuthenticationStore, UserAuthenticationStore>();
        services.AddScoped<IPortalAuthenticationService, AuthenticationService>();
        services.AddScoped<DevelopmentSeeder>();
        services.AddScoped<IPartnerAdminService, PartnerAdminService>();
        services.AddScoped<PartnerPortal.Application.Programs.IProgramService, PartnerPortal.Infrastructure.Programs.ProgramService>();
        services.AddScoped<PartnerPortal.Application.Workspace.IWorkspaceService, PartnerPortal.Infrastructure.Workspace.WorkspaceService>();
        services.AddScoped<PartnerPortal.Application.Knowledge.IKnowledgeService, PartnerPortal.Infrastructure.Knowledge.KnowledgeService>();
        services.AddScoped<PartnerPortal.Application.Leads.IStatusAdminService, PartnerPortal.Infrastructure.Leads.StatusAdminService>();
        services.AddScoped<PartnerPortal.Application.Leads.IPartnerLeadService, PartnerPortal.Infrastructure.Leads.PartnerLeadService>();
        services.AddScoped<PartnerPortal.Application.Leads.IChannelDashboardService, PartnerPortal.Infrastructure.Leads.ChannelDashboardService>();
        services.AddAmoCrmIntegration(configuration);
        services.AddHostedService<PartnerPortal.Infrastructure.Workspace.LeadPollingWorker>();
        var dataProtection = services.AddDataProtection().SetApplicationName("PartnerPortal");
        var keyPath = configuration["DataProtection:KeyPath"];
        if (!string.IsNullOrWhiteSpace(keyPath))
        {
            var absolutePath = Path.GetFullPath(keyPath, environment.ContentRootPath);
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(absolutePath));
            if (OperatingSystem.IsWindows()) dataProtection.ProtectKeysWithDpapi();
        }
        return services;
    }
}
