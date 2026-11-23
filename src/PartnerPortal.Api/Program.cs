using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using PartnerPortal.Api.Configuration;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Api.Errors;
using PartnerPortal.Api.Health;
using PartnerPortal.Infrastructure;
using PartnerPortal.Infrastructure.Authentication;
using PartnerPortal.Infrastructure.Persistence;
using Serilog;

Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    // Optional untracked local overrides; environment variables remain higher priority.
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
        .AddEnvironmentVariables();

    builder.Services.AddSerilog((services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddOptions<PortalOptions>()
        .BindConfiguration(PortalOptions.SectionName)
        .ValidateDataAnnotations()
        .Validate(options => options.AllowedOrigins.All(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https"
            && uri.GetLeftPart(UriPartial.Authority) == origin),
            "AllowedOrigins must contain exact HTTP(S) origins, without paths or wildcards.")
        .Validate(options => !options.ApplyMigrationsOnStartup || builder.Environment.IsDevelopment(),
            "Automatic migrations are allowed only in Development. Apply production migrations explicitly.")
        .ValidateOnStart();

    builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<PartnerPortal.Application.Authentication.ICurrentActor, CurrentActor>();
    builder.Services.AddPortalAuthentication(builder.Configuration, builder.Environment);
    var trustedProxy = builder.Configuration["ReverseProxy:KnownProxy"];
    if (!string.IsNullOrWhiteSpace(trustedProxy))
    {
        if (!System.Net.IPAddress.TryParse(trustedProxy, out var proxyAddress)) throw new InvalidOperationException("ReverseProxy:KnownProxy must be an IP address.");
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Add(proxyAddress); options.ForwardLimit = 1;
        });
    }
    builder.Services.AddControllers(options => options.Filters.AddService<CsrfValidationFilter>());
    builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    {
        // Never include internal exception details, even in Development.
        if (context.ProblemDetails.Status >= 500)
        {
            context.ProblemDetails.Title = "An unexpected error occurred.";
            context.ProblemDetails.Detail = null;
        }
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    });
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
        .WithOrigins(builder.Configuration.GetSection("Portal:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
    builder.Services.AddHealthChecks()
        .AddCheck("application", () => HealthCheckResult.Healthy(), tags: ["live"])
        .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"], timeout: TimeSpan.FromSeconds(10));
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Partner Portal API", Version = "v1",
            Description = "Restricted partner interface for amoCRM. HTTP-only cookie authentication; fetch /api/auth/csrf before login and modifying requests."
        });
        options.OperationFilter<CsrfOperationFilter>();
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory,
            $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
    });

    var app = builder.Build();
    app.UseForwardedHeaders();
    app.UseExceptionHandler();
    app.UseSerilogRequestLogging();
    app.UseStatusCodePages();
    if (!app.Environment.IsDevelopment()) app.UseHsts();
    app.UseHttpsRedirection();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseRouting();
    app.UseCors("Frontend");
    app.UseMiddleware<OrganizationMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    if (app.Services.GetRequiredService<IOptions<PortalOptions>>().Value.ApplyMigrationsOnStartup)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PortalDbContext>().Database.MigrateAsync();
        Log.Information("Development database migrations applied");
    }

    if (app.Services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value.Enabled)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
    }

    var healthOptions = new HealthCheckOptions { ResponseWriter = WriteHealthResponse };
    app.MapHealthChecks("/health", healthOptions).WithMetadata(new PublicHealthEndpoint()).AllowAnonymous();
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = registration => registration.Tags.Contains("live"),
        ResponseWriter = WriteHealthResponse
    }).WithMetadata(new PublicHealthEndpoint()).AllowAnonymous();
    app.MapControllers();
    Log.Information("Starting Partner Portal in {Environment}", app.Environment.EnvironmentName);
    await app.RunAsync();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Partner Portal terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

static Task WriteHealthResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    // Public health responses intentionally contain no connection strings or exceptions.
    return context.Response.WriteAsync(JsonSerializer.Serialize(new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(entry => new { name = entry.Key, status = entry.Value.Status.ToString() })
    }), context.RequestAborted);
}

public partial class Program;
