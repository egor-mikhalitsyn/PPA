using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.AmoCrm;

namespace PartnerPortal.Infrastructure.AmoCrm;

public static class AmoCrmRegistration
{
    public static IServiceCollection AddAmoCrmIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AmoCrmOptions>().Bind(configuration.GetSection("AmoCrm"))
            .Validate(options => options.UseMock || options.ConnectionConfigured,
                "Configure the HTTPS amoCRM account URL, ClientId, ClientSecret and RedirectUri for real mode.")
            .Validate(options => options.UseMock || options.IdentificationMode != PartnerIdentificationMode.CustomField || options.PartnerFieldId > 0,
                "Set AmoCrm:PartnerFieldId to the partner ownership custom field ID.")
            .Validate(options => options.MaxPages is >= 1 and <= 1000 && options.PollIntervalSeconds is >= 60 and <= 86400,
                "Invalid amoCRM pagination or polling limits.")
            .Validate(options => options.PaymentRecordsFieldId == 0 || options.PaymentAmountFieldId == 0 && options.PaymentDateFieldId == 0 && options.PaymentReferenceFieldId == 0,
                "Select one payment mapping: receipt list or individual fields.")
            .Validate(options => options.PaymentAmountFieldId == 0 && options.PaymentDateFieldId == 0 && options.PaymentReferenceFieldId == 0 || options.PaymentAmountFieldId > 0 && options.PaymentDateFieldId > 0 && options.PaymentReferenceFieldId > 0,
                "All three confirmed-payment fields must be configured together.")
            .Validate(options => Enum.IsDefined(options.IdentificationMode), "Unknown amoCRM partner identification mode.")
            .ValidateOnStart();
        services.AddSingleton<AmoDiagnostics>();
        services.AddScoped<OrganizationAmoOptions>();
        services.AddScoped<IAmoConfigurationService, AmoConfigurationService>();
        services.AddHttpClient("amoCRM", client => { client.Timeout = TimeSpan.FromSeconds(20); client.MaxResponseContentBufferSize = 5 * 1024 * 1024; })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
        services.AddScoped<AmoIntegrationService>();
        services.AddScoped<IAmoIntegrationService>(p => p.GetRequiredService<AmoIntegrationService>());
        services.AddScoped<RealAmoCrmService>();
        services.AddScoped<IPartnerLeadMatcher>(provider =>
            provider.GetRequiredService<OrganizationAmoOptions>().Value.IdentificationMode switch
            {
                PartnerIdentificationMode.CustomField => new CustomFieldPartnerLeadMatcher(),
                PartnerIdentificationMode.Tag => new TagPartnerLeadMatcher(),
                _ => throw new InvalidOperationException("Unknown amoCRM partner identification mode.")
            });
        services.AddScoped<IAmoCrmService>(provider =>
        {
            // Validate even when the adapter is resolved outside the ASP.NET host.
            var options = provider.GetRequiredService<OrganizationAmoOptions>().Value;
            return options.UseMock ? new MockAmoCrmService(provider.GetRequiredService<IPartnerLeadMatcher>()) : provider.GetRequiredService<RealAmoCrmService>();
        });
        return services;
    }
}
