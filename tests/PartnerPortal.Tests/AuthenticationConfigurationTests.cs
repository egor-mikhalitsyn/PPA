using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Infrastructure.Authentication;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class AuthenticationConfigurationTests
{
    [Fact]
    public void ProductionCannotEnableDevelopmentAccounts()
    {
        using var services = CreateServices("Production", enabled: true);
        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("weak")]
    [InlineData("            ")]
    public void SeedRequiresPasswordsFromConfiguration(string password)
    {
        using var services = CreateServices("Development", enabled: true, password);
        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value);
    }

    [Fact]
    public void CookiesAreAlwaysSecureInProductionAndHaveFixedLifetime()
    {
        using var services = CreateServices("Production", enabled: false);
        var cookie = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
        Assert.Equal(Microsoft.AspNetCore.Http.CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(TimeSpan.FromHours(8), cookie.ExpireTimeSpan);
        Assert.False(cookie.SlidingExpiration);
    }

    private static ServiceProvider CreateServices(string environment, bool enabled, string password = "Test-password-2026!")
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DevelopmentSeed:Enabled"] = enabled.ToString(),
            ["DevelopmentSeed:AdminPassword"] = password,
            ["DevelopmentSeed:PartnerPassword"] = password
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddPortalAuthentication(configuration, new TestEnvironment { EnvironmentName = environment });
        return services.BuildServiceProvider();
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "PartnerPortal.Tests";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
