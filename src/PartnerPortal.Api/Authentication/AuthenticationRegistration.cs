using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using PartnerPortal.Infrastructure.Authentication;

namespace PartnerPortal.Api.Authentication;

public static class AuthenticationRegistration
{
    public static IServiceCollection AddPortalAuthentication(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var securePolicy = environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        services.AddScoped<PortalCookieEvents>();
        services.AddScoped<CsrfValidationFilter>();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "PartnerPortal.Session";
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
            options.Cookie.Path = "/";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = false;
            options.EventsType = typeof(PortalCookieEvents);
        });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
            options.AddPolicy("Partner", policy => policy.RequireRole("Partner"));
        });
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "PartnerPortal.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("registration", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 20, Window = TimeSpan.FromHours(1), QueueLimit = 0, AutoReplenishment = true }));
            options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
                }));
        });
        services.AddOptions<DevelopmentSeedOptions>().Bind(configuration.GetSection("DevelopmentSeed"))
            .Validate(options => !options.Enabled || environment.IsDevelopment(),
                "DevelopmentSeed may be enabled only in Development.")
            .Validate(options => !options.Enabled || (IsValidSeedPassword(options.AdminPassword) && IsValidSeedPassword(options.PartnerPassword)),
                "DevelopmentSeed requires AdminPassword and PartnerPassword of 12 to 128 characters, including non-whitespace.")
            .ValidateOnStart();
        return services;
    }

    private static bool IsValidSeedPassword(string password) => password.Length is >= 12 and <= 128 && !string.IsNullOrWhiteSpace(password);
}
