using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PartnerPortal.Infrastructure.Persistence;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class ApiFoundationTests
{
    [Fact]
    public async Task LivenessDoesNotDependOnTheDatabase()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
        Assert.DoesNotContain("database", body);
    }

    [Fact]
    public async Task ReadinessReturns503WithoutExposingDatabaseDetails()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Unhealthy", body);
        Assert.DoesNotContain("Username", body);
        Assert.DoesNotContain("Password", body);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact]
    public async Task ExceptionResponseContainsOnlySafeProblemDetails()
    {
        await using var factory = CreateFactory();
        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/test-only/failure");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
        Assert.DoesNotContain("internal-secret", body);
        Assert.DoesNotContain("stackTrace", body);
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.Unauthorized)]
    public async Task SwaggerIsAvailableOnlyInDevelopment(string environment, HttpStatusCode expected)
    {
        await using var factory = CreateFactory(environment);
        using var client = CreateClient(factory);
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(expected, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory(string environment = "Development") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Portal:ApplyMigrationsOnStartup"] = "false",
                    ["DevelopmentSeed:Enabled"] = "false"
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDataProtectionProvider>();
                services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
                services.RemoveAll<DbContextOptions<PortalDbContext>>();
                services.AddDbContext<PortalDbContext>(options => options.UseNpgsql(
                    "Host=127.0.0.1;Port=1;Database=unavailable;Username=test;Timeout=1;Pooling=false"));
                services.AddControllers().AddApplicationPart(typeof(FailureTestController).Assembly);
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
}

// This controller is discovered only by the test host, never by the production API.
[ApiController]
[AllowAnonymous]
public sealed class FailureTestController : ControllerBase
{
    [HttpGet("/test-only/failure")]
    public IActionResult Fail() => throw new InvalidOperationException("internal-secret");
}
