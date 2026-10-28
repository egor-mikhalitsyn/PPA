using System.ComponentModel.DataAnnotations;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Application.Authentication;

public sealed class LoginRequest
{
    [Required, StringLength(100)]
    public string Login { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;
}

public sealed record CurrentUserDto(int Id, string Login, string Role, int? PartnerId);

// Internal session material; never return this record from an HTTP endpoint.
public sealed record AuthenticatedAccount(CurrentUserDto User, string SessionStamp);

public interface IPortalAuthenticationService
{
    Task<AuthenticatedAccount?> AuthenticateAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthenticatedAccount?> GetActiveAccountAsync(int userId, CancellationToken cancellationToken);
}

public interface IUserAuthenticationStore
{
    Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken);
    Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public enum PasswordVerification { Failed, Success, NeedsRehash }

public interface IUserPasswordService
{
    string Hash(User user, string password);
    PasswordVerification Verify(User user, string password);
    void VerifyDummy(string password);
    string GetSessionStamp(User user);
}
