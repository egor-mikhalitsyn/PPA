using PartnerPortal.Application.Authentication;

namespace PartnerPortal.Api.Authentication;

public sealed class CurrentActor(IHttpContextAccessor accessor) : ICurrentActor
{
    public int? UserId => (accessor.HttpContext?.Items[PortalCookieEvents.AccountItem] as CurrentUserDto)?.Id;
}
