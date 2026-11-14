using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Authentication;

public sealed class UserPasswordService : IUserPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();
    private readonly User _dummy = new();

    public UserPasswordService()
    {
        _dummy.PasswordHash = _hasher.HashPassword(_dummy, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordVerification Verify(User user, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(user, user.PasswordHash, password) switch
            {
                PasswordVerificationResult.Success => PasswordVerification.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.NeedsRehash,
                _ => PasswordVerification.Failed
            };
        }
        catch (FormatException)
        {
            // Invalid legacy/corrupt hashes must never authenticate a user.
            VerifyDummy(password);
            return PasswordVerification.Failed;
        }
    }

    public void VerifyDummy(string password) => _hasher.VerifyHashedPassword(_dummy, _dummy.PasswordHash, password);

    // A password change alters this fingerprint and invalidates previously issued sessions.
    // The fingerprint exists only inside the encrypted authentication ticket.
    public string GetSessionStamp(User user) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash + ":" + user.SessionVersion)));
}
