using Microsoft.EntityFrameworkCore;
using PartnerPortal.Infrastructure.Organizations;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Api.Authentication;

public sealed class OrganizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext http, OrganizationContext organization, PortalDbContext db)
    {
        if (http.Request.Path.StartsWithSegments("/health") || http.Request.Path.StartsWithSegments("/swagger"))
        { await next(http); return; }
        var header = http.Request.Headers["X-Organization-Slug"];
        if (header.Count > 1) { http.Response.StatusCode = 400; return; }
        var slug = header.Count == 0 ? "default" : header.ToString();
        if (!System.Text.RegularExpressions.Regex.IsMatch(slug, "^[a-z][a-z0-9-]{2,47}$"))
        { http.Response.StatusCode = 400; return; }
        if (slug == "default" && (http.Request.Path == "/api/organizations/register" || http.Request.Path == "/api/auth/csrf"))
        { organization.Select(1); await next(http); return; }
        var id = await db.Organizations.AsNoTracking().Where(o => o.Slug == slug && o.IsActive).Select(o => (int?)o.Id).SingleOrDefaultAsync(http.RequestAborted);
        if (id is null) { http.Response.StatusCode = 404; return; }
        organization.Select(id.Value); await next(http);
    }
}
