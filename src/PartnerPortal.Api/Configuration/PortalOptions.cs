using System.ComponentModel.DataAnnotations;

namespace PartnerPortal.Api.Configuration;

public sealed class PortalOptions
{
    public const string SectionName = "Portal";

    [Required, MinLength(1)]
    public string[] AllowedOrigins { get; set; } = [];

    public bool ApplyMigrationsOnStartup { get; set; }
}
