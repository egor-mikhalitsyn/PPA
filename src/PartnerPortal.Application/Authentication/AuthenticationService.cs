using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Application.Authentication;

public sealed class AuthenticationService(
    IUserAuthenticationStore store, IUserPasswordService passwords) : IPortalAuthenticationService
{
    public async Task<AuthenticatedAccount?> AuthenticateAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        var user = await store.FindByLoginAsync(login, cancellationToken);
        if (user is null)
        {
            // Unknown logins still perform expensive password verification.
            passwords.VerifyDummy(request.Password);
            return null;
        }

        var verification = passwords.Verify(user, request.Password);
        if (verification == PasswordVerification.Failed || !IsActive(user)) return null;
        if (verification == PasswordVerification.NeedsRehash)
        {
            user.PasswordHash = passwords.Hash(user, request.Password);
            await store.SaveChangesAsync(cancellationToken);
        }
        return ToAccount(user);
    }

    public async Task<AuthenticatedAccount?> GetActiveAccountAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await store.FindByIdAsync(userId, cancellationToken);
        return user is not null && IsActive(user) ? ToAccount(user) : null;
    }

    private static bool IsActive(User user) => user.IsActive && user.Role switch
    {
        UserRole.Admin => user.PartnerId is null,
        UserRole.Partner => user.PartnerId is not null && user.Partner is { IsActive: true },
        _ => false
    };

    private AuthenticatedAccount ToAccount(User user) => new(
        new CurrentUserDto(user.Id, user.Login, user.Role.ToString(), user.PartnerId),
        passwords.GetSessionStamp(user));
}
