using PartnerPortal.Application.AmoCrm;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class MockAmoCrmService(IPartnerLeadMatcher matcher) : IAmoCrmService
{
    private sealed record MockLead(AmoLeadDto Data, AmoLeadOwnership Ownership);

    private static readonly IReadOnlyCollection<AmoStatusDto> Statuses = Array.AsReadOnly(new[]
    {
        new AmoStatusDto(1001, "Первичный контакт"),
        new AmoStatusDto(1002, "Переговоры"),
        new AmoStatusDto(1003, "Коммерческое предложение"),
        new AmoStatusDto(142, "Успешно реализовано"),
        new AmoStatusDto(143, "Закрыто и не реализовано")
    });

    private static readonly IReadOnlyCollection<MockLead> Leads = Array.AsReadOnly(new[]
    {
        Lead(17001, "Romashka LLC", "SEO", 1002, 70000m, "2026-10-01", "2026-10-03", "17", "PARTNER_VPSVILLE"),
        Lead(17002, "Vector LLC", "GEO", 1003, 95000m, "2026-09-28", "2026-10-02", "17", "PARTNER_VPSVILLE"),
        Lead(17003, "Online Store X", "SEO", 142, 120000m, "2026-09-22", "2026-10-01", "17", "PARTNER_VPSVILLE"),
        Lead(17004, "Northwind", "SEO", 1001, null, "2026-09-20", "2026-09-21", "17", "PARTNER_VPSVILLE"),
        Lead(17005, "Bright Studio", "GEO", 143, 45000m, "2026-09-15", "2026-09-27", "17", "PARTNER_VPSVILLE"),
        Lead(17006, "Market Lab", "SEO", 142, 85000m, "2026-09-10", "2026-09-25", "17", "PARTNER_VPSVILLE"),
        Lead(18001, "Orbit Systems", "SEO", 1001, 65000m, "2026-10-02", "2026-10-03", "18", "PARTNER_X"),
        Lead(18002, "Atlas Retail", "GEO", 1003, 110000m, "2026-09-29", "2026-10-02", "18", "PARTNER_X"),
        Lead(18003, "Greenline", "SEO", 142, 90000m, "2026-09-18", "2026-09-30", "18", "PARTNER_X"),
        Lead(18004, "City Works", "GEO", 143, 50000m, "2026-09-12", "2026-09-23", "18", "PARTNER_X")
    });

    public Task<IReadOnlyCollection<AmoLeadDto>> GetPartnerLeadsAsync(AmoPartnerReference partner, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidatePartner(partner);
        IReadOnlyCollection<AmoLeadDto> result = Array.AsReadOnly(Leads
            .Where(lead => matcher.BelongsToPartner(lead.Ownership, partner))
            .Select(lead => lead.Data).OrderByDescending(lead => lead.CreatedAt).ThenByDescending(lead => lead.Id).ToArray());
        return Task.FromResult(result);
    }

    public Task<AmoLeadDto?> GetPartnerLeadByIdAsync(long leadId, AmoPartnerReference partner, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidatePartner(partner);
        if (leadId <= 0) throw new ArgumentOutOfRangeException(nameof(leadId));
        var lead = Leads.SingleOrDefault(lead => lead.Data.Id == leadId);
        return Task.FromResult(lead is not null && matcher.BelongsToPartner(lead.Ownership, partner) ? lead.Data : null);
    }

    public Task<IReadOnlyCollection<AmoStatusDto>> GetStatusesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Statuses);
    }

    private static void ValidatePartner(AmoPartnerReference partner)
    {
        ArgumentNullException.ThrowIfNull(partner);
        if (string.IsNullOrWhiteSpace(partner.Identifier))
            throw new ArgumentException("A partner identifier is required.", nameof(partner));
    }

    private static MockLead Lead(long id, string name, string service, long status, decimal? price,
        string created, string updated, string identifier, string tag)
    {
        static DateTime ParseUtc(string value) => DateTime.SpecifyKind(DateTime.ParseExact(value, "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        return new MockLead(new AmoLeadDto(id, name, service, status, price, ParseUtc(created), ParseUtc(updated)),
            new AmoLeadOwnership(Array.AsReadOnly(new[] { identifier }), Array.AsReadOnly(new[] { tag, service })));
    }
}
