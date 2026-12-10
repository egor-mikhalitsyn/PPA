using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Authentication;
using Xunit;

namespace PartnerPortal.Tests;

public sealed class AuthenticationServiceTests
{
    private const string Password = "Test-password-2026!";
    private readonly UserPasswordService _passwords = new();

    [Fact]
    public async Task CorrectPasswordReturnsOnlyPublicIdentityAndNormalizesLogin()
    {
        var user = CreatePartnerUser();
        var service = new AuthenticationService(new TestStore(user), _passwords);
        var result = await service.AuthenticateAsync(new LoginRequest { Login = " VPSVILLE ", Password = Password }, default);
        Assert.NotNull(result);
        Assert.Equal(new CurrentUserDto(12, "vpsville", "Partner", 17), result.User);
        Assert.NotEqual(user.PasswordHash, result.SessionStamp);
    }

    [Theory]
    [InlineData("invalid-password")]
    [InlineData("test-password-2026!")]
    public async Task InvalidPasswordIsRejected(string password)
    {
        var service = new AuthenticationService(new TestStore(CreatePartnerUser()), _passwords);
        Assert.Null(await service.AuthenticateAsync(new LoginRequest { Login = "vpsville", Password = password }, default));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task InactiveUserOrPartnerCannotAuthenticate(bool activeUser, bool activePartner)
    {
        var user = CreatePartnerUser();
        user.IsActive = activeUser;
        user.Partner!.IsActive = activePartner;
        var service = new AuthenticationService(new TestStore(user), _passwords);
        Assert.Null(await service.AuthenticateAsync(new LoginRequest { Login = "vpsville", Password = Password }, default));
        Assert.Null(await service.GetActiveAccountAsync(user.Id, default));
    }

    [Fact]
    public async Task UnknownLoginIsRejected()
    {
        var service = new AuthenticationService(new TestStore(CreatePartnerUser()), _passwords);
        Assert.Null(await service.AuthenticateAsync(new LoginRequest { Login = "unknown", Password = Password }, default));
    }

    [Fact]
    public async Task AdminAuthenticatesWithoutPartnerAssociation()
    {
        var user = new User { Id = 1, Login = "admin", Role = UserRole.Admin };
        user.PasswordHash = _passwords.Hash(user, Password);
        var service = new AuthenticationService(new TestStore(user), _passwords);
        var result = await service.AuthenticateAsync(new LoginRequest { Login = "admin", Password = Password }, default);
        Assert.NotNull(result);
        Assert.Equal("Admin", result.User.Role);
        Assert.Null(result.User.PartnerId);
    }

    [Fact]
    public async Task SuccessfulLoginUpgradesLegacyPasswordHash()
    {
        var user = CreatePartnerUser();
        user.PasswordHash = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
        })).HashPassword(user, Password);
        var original = user.PasswordHash;
        var store = new TestStore(user);
        var result = await new AuthenticationService(store, _passwords).AuthenticateAsync(
            new LoginRequest { Login = "vpsville", Password = Password }, default);
        Assert.NotNull(result);
        Assert.NotEqual(original, user.PasswordHash);
        Assert.True(store.Saved);
        Assert.Equal(PasswordVerification.Success, _passwords.Verify(user, Password));
        Assert.Equal(_passwords.GetSessionStamp(user), result.SessionStamp);
    }

    [Fact]
    public void PasswordHashesAreSaltedAndPasswordChangeAltersSessionStamp()
    {
        var user = CreatePartnerUser();
        var originalStamp = _passwords.GetSessionStamp(user);
        Assert.DoesNotContain(Password, user.PasswordHash);
        Assert.NotEqual(user.PasswordHash, _passwords.Hash(user, Password));
        user.PasswordHash = _passwords.Hash(user, "Changed-password-2026!");
        Assert.NotEqual(originalStamp, _passwords.GetSessionStamp(user));
    }

    [Fact]
    public async Task CorruptHashDoesNotAuthenticate()
    {
        var user = CreatePartnerUser();
        user.PasswordHash = "not-a-password-hash";
        Assert.Null(await new AuthenticationService(new TestStore(user), _passwords).AuthenticateAsync(
            new LoginRequest { Login = "vpsville", Password = Password }, default));
    }

    private User CreatePartnerUser()
    {
        var user = new User
        {
            Id = 12, Login = "vpsville", Role = UserRole.Partner, PartnerId = 17,
            Partner = new Partner { Id = 17, Name = "VPSville", AmoPartnerIdentifier = "17" }
        };
        user.PasswordHash = _passwords.Hash(user, Password);
        return user;
    }

    private sealed class TestStore(User user) : IUserAuthenticationStore
    {
        public bool Saved { get; private set; }
        public Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken) => Task.FromResult(login == user.Login ? user : null);
        public Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken) => Task.FromResult(id == user.Id ? user : null);
        public Task SaveChangesAsync(CancellationToken cancellationToken) { Saved = true; return Task.CompletedTask; }
    }
}
