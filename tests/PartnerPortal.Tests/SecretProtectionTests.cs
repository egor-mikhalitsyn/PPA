using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using PartnerPortal.Infrastructure.Security;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class SecretProtectionTests
{
    [Fact]
    public void TokensAreEncryptedAndCanBeRecoveredByTheSameProvider()
    {
        var provider = new EphemeralDataProtectionProvider();
        var protector = new DataProtectionSecretProtector(provider);
        const string token = "test-oauth-token";

        var encrypted = protector.Protect(token);

        Assert.NotEqual(token, encrypted);
        Assert.DoesNotContain(token, encrypted);
        Assert.Equal(token, new DataProtectionSecretProtector(provider).Unprotect(encrypted));
    }

    [Fact]
    public void DifferentKeyCannotDecryptTokens()
    {
        var protector = new DataProtectionSecretProtector(new EphemeralDataProtectionProvider());
        var other = new DataProtectionSecretProtector(new EphemeralDataProtectionProvider());
        Assert.Throws<CryptographicException>(() => other.Unprotect(protector.Protect("test-token")));
    }
}
