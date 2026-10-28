using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Application.Workspace;

public static class RewardPolicy
{
    public static RewardTerms? Select(IEnumerable<RewardTerms> terms, int partnerId, string? service, DateTime paidAt) =>
        terms.Where(t => (t.PartnerId is null || t.PartnerId == partnerId) && t.EffectiveFrom <= DateOnly.FromDateTime(paidAt.ToUniversalTime())
                && (t.Service == "" || string.Equals(t.Service, service?.Trim(), StringComparison.Ordinal)))
            .OrderByDescending(t => t.PartnerId.HasValue).ThenByDescending(t => t.Service != "")
            .ThenByDescending(t => t.EffectiveFrom).ThenByDescending(t => t.Id).FirstOrDefault();

    public static decimal Amount(RewardTerms terms, decimal confirmedPayment) => terms.Calculation == "Fixed"
        ? terms.FixedAmount : decimal.Round(confirmedPayment * terms.Percent / 100m, 2, MidpointRounding.AwayFromZero);

    public static TermsDto Dto(RewardTerms t) => new(t.Id, t.EffectiveFrom, t.Model, t.Percent, t.Description,
        t.Service, t.Calculation, t.FixedAmount, t.PartnerId is null);
}
