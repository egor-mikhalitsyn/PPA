using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.AmoCrm;

// Each request/background scope loads only its company's encrypted settings.
public sealed class OrganizationAmoOptions(PortalDbContext db, IOptions<AmoCrmOptions> legacy)
{
    private AmoCrmOptions? cached;
    public AmoCrmOptions Value => cached ??= Load();
    private AmoCrmOptions Load()
    {
        var record = db.OrganizationCrmConnections.AsNoTracking().SingleOrDefault(c => c.Id == 1);
        return record is not null ? JsonSerializer.Deserialize<AmoCrmOptions>(record.SettingsJson)!
            : db.CurrentOrganizationId == 1 ? legacy.Value : new AmoCrmOptions();
    }
    public void Reset() => cached = null;
}
