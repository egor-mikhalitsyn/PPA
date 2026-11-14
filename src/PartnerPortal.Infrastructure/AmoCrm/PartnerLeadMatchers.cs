using PartnerPortal.Application.AmoCrm;

namespace PartnerPortal.Infrastructure.AmoCrm;

public sealed class CustomFieldPartnerLeadMatcher : IPartnerLeadMatcher
{
    public bool BelongsToPartner(AmoLeadOwnership ownership, AmoPartnerReference partner) =>
        !string.IsNullOrWhiteSpace(partner.Identifier)
        && ownership.PartnerIdentifiers.Count == 1
        && string.Equals(ownership.PartnerIdentifiers.Single(), partner.Identifier, StringComparison.Ordinal);
}

public sealed class TagPartnerLeadMatcher : IPartnerLeadMatcher
{
    public bool BelongsToPartner(AmoLeadOwnership ownership, AmoPartnerReference partner) =>
        !string.IsNullOrWhiteSpace(partner.Tag)
        && ownership.Tags.Contains(partner.Tag, StringComparer.Ordinal);
}
