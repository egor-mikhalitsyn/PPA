using PartnerPortal.Application.Organizations;

namespace PartnerPortal.Infrastructure.Organizations;

public sealed class OrganizationContext : IOrganizationContext
{
    public int Id { get; private set; } = 1;
    private bool selected;
    public void Select(int id)
    {
        if (id <= 0 || selected) throw new InvalidOperationException("Organization scope cannot be changed.");
        Id = id; selected = true;
    }
}
