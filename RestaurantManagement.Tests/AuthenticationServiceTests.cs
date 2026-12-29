using Microsoft.Extensions.Configuration;
using SwapDigit.Api.Services;
using SwapDigit.Application.Abstractions.Persistence;
using Xunit;

namespace RestaurantManagement.Tests;

public sealed class AuthenticationServiceTests
{
    private const string ValidPassword = "StrongPass1!";

    [Fact]
    public async Task RegisterOwnerAsync_StoresOwnerAndReturnsAuthenticatedProfile()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var result = await service.RegisterOwnerAsync(new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "+91 9876543210", ValidPassword), CancellationToken.None);
        Assert.NotEqual(Guid.Empty, result.User.OwnerId);
        Assert.Equal("Faizan Ali", result.User.FullName);
        Assert.Equal("faizan@example.com", result.User.Email);
        Assert.Equal("+91 9876543210", result.User.MobileNumber);
        Assert.StartsWith("eyJ", result.AccessToken);
        Assert.Single(repository.Owners);
    }

    [Theory]
    [InlineData("", "faizan@example.com", "9876543210", ValidPassword)]
    [InlineData("Faizan Ali", "not-an-email", "9876543210", ValidPassword)]
    [InlineData("Faizan Ali", "faizan@example.com", "12345", ValidPassword)]
    [InlineData("Faizan Ali", "faizan@example.com", "abc9876543210", ValidPassword)]
    [InlineData("Faizan Ali", "faizan@example.com", "9876543210", "weak")]
    public async Task RegisterOwnerAsync_RejectsInvalidOwnerFields(string fullName, string email, string mobile, string password)
    {
        var service = CreateService(new FakeOwnerAccountRepository());
        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterOwnerAsync(new RegisterOwnerRequest(fullName, email, mobile, password), CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_AcceptsEmailAndMobile_AndRejectsWrongPassword()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        await service.RegisterOwnerAsync(new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "+91 9876543210", ValidPassword), CancellationToken.None);
        Assert.NotNull(await service.LoginAsync("FAIZAN@example.com", ValidPassword, CancellationToken.None));
        Assert.NotNull(await service.LoginAsync("9876543210", ValidPassword, CancellationToken.None));
        Assert.Null(await service.LoginAsync("faizan@example.com", "WrongPass1!", CancellationToken.None));
    }

    [Fact]
    public async Task ChangePasswordAsync_ChangesPasswordAndRevokesPreviousTokenVersion()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var registration = await service.RegisterOwnerAsync(new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword), CancellationToken.None);
        var oldTokenVersion = repository.Owners.Single().TokenVersion;
        await service.ChangePasswordAsync(registration.User.OwnerId,
            new ChangePasswordRequest("faizan@example.com", ValidPassword, "NewStrongPass2!", "NewStrongPass2!"), CancellationToken.None);
        Assert.Equal(oldTokenVersion + 1, repository.Owners.Single().TokenVersion);
        Assert.Null(await service.RefreshAsync(registration.RefreshToken, CancellationToken.None));
        Assert.NotNull(await service.LoginAsync("faizan@example.com", "NewStrongPass2!", CancellationToken.None));
        Assert.Null(await service.LoginAsync("faizan@example.com", ValidPassword, CancellationToken.None));
    }

    [Fact]
    public async Task ChangePasswordAsync_RequiresAccountIdentifierAndCurrentPassword()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var registration = await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword),
            CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.ChangePasswordAsync(registration.User.OwnerId,
                new ChangePasswordRequest("", "", "NewStrongPass2!", "NewStrongPass2!"),
                CancellationToken.None));
    }

    [Fact]
    public async Task RefreshAsync_RotatesRefreshTokenAndRejectsReuse()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var initial = await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword), CancellationToken.None);

        var refreshed = await service.RefreshAsync(initial.RefreshToken, CancellationToken.None);
        Assert.NotNull(refreshed);
        Assert.NotEqual(initial.RefreshToken, refreshed!.RefreshToken);
        Assert.Null(await service.RefreshAsync(initial.RefreshToken, CancellationToken.None));
        Assert.NotNull(await service.RefreshAsync(refreshed.RefreshToken, CancellationToken.None));
    }

    [Fact]
    public async Task LogoutRevokesAllSessions()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var registration = await service.RegisterOwnerAsync(new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword), CancellationToken.None);
        await service.RevokeSessionsAsync(registration.User.OwnerId, CancellationToken.None);
        Assert.Equal(1, repository.Owners.Single().TokenVersion);
        Assert.Null(await service.RefreshAsync(registration.RefreshToken, CancellationToken.None));
    }

    [Fact]
    public async Task PasswordRecovery_RequiresOtpAndRevokesExistingSessions()
    {
        var repository = new FakeOwnerAccountRepository();
        var emailSender = new FakeEmailSender();
        var service = CreateService(repository, emailSender);
        var initial = await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword), CancellationToken.None);

        await service.RequestPasswordResetOtpAsync("faizan@example.com", CancellationToken.None);
        var otp = System.Text.RegularExpressions.Regex.Match(emailSender.Body ?? string.Empty, @"\b\d{6}\b").Value;
        Assert.Equal(6, otp.Length);

        var resetToken = await service.VerifyPasswordResetOtpAsync(
            new VerifyPasswordResetOtpRequest("faizan@example.com", otp), CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(resetToken));

        await service.CompletePasswordResetAsync(
            new ResetPasswordRequest("faizan@example.com", resetToken!, "NewStrongPass2!", "NewStrongPass2!"),
            CancellationToken.None);

        Assert.Equal(1, repository.Owners.Single().TokenVersion);
        Assert.Null(await service.RefreshAsync(initial.RefreshToken, CancellationToken.None));
        Assert.NotNull(await service.LoginAsync("faizan@example.com", "NewStrongPass2!", CancellationToken.None));
        Assert.Null(await service.LoginAsync("faizan@example.com", ValidPassword, CancellationToken.None));
    }

    [Fact]
    public async Task PasswordRecovery_RejectsWrongOtp()
    {
        var repository = new FakeOwnerAccountRepository();
        var emailSender = new FakeEmailSender();
        var service = CreateService(repository, emailSender);
        await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword), CancellationToken.None);
        await service.RequestPasswordResetOtpAsync("faizan@example.com", CancellationToken.None);

        var actualOtp = System.Text.RegularExpressions.Regex.Match(emailSender.Body ?? string.Empty, @"\b\d{6}\b").Value;
        var wrongOtp = (actualOtp[0] == '0' ? "1" : "0") + actualOtp[1..];
        Assert.Null(await service.VerifyPasswordResetOtpAsync(
            new VerifyPasswordResetOtpRequest("faizan@example.com", wrongOtp), CancellationToken.None));
    }

    private static AuthenticationService CreateService(FakeOwnerAccountRepository repository, FakeEmailSender? emailSender = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Authentication:JwtSigningKey"] = new string('K', 64),
            ["Authentication:Issuer"] = "SwapDigit.Tests",
            ["Authentication:Audience"] = "SwapDigit.Tests.Client"
        };
        return new AuthenticationService(repository, new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), emailSender);
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public string? Body { get; private set; }
        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            Body = htmlBody;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOwnerAccountRepository : IOwnerAccountRepository
    {
        public List<OwnerAccount> Owners { get; } = [];
        private readonly Dictionary<string, (Guid OwnerId, DateTimeOffset ExpiresAtUtc)> _refreshTokens = [];
        private string? _otpHash;
        private DateTimeOffset _otpExpiresAtUtc;
        private DateTimeOffset _otpLastSentAtUtc;
        private int _otpAttempts;
        private string? _resetTokenHash;
        private DateTimeOffset _resetTokenExpiresAtUtc;
        public Task CreateAsync(OwnerAccount owner, CancellationToken cancellationToken = default) { Owners.Add(owner); return Task.CompletedTask; }
        public Task<OwnerAccount?> GetByIdentifierAsync(string normalizedIdentifier, CancellationToken cancellationToken = default) =>
            Task.FromResult(Owners.FirstOrDefault(x => x.NormalizedEmail == normalizedIdentifier || x.NormalizedMobileNumber == normalizedIdentifier));
        public Task<OwnerAccount?> GetByIdAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Owners.FirstOrDefault(x => x.OwnerId == ownerId));
        public Task UpdatePasswordAsync(Guid ownerId, string passwordHash, CancellationToken cancellationToken = default)
        {
            var index = Owners.FindIndex(x => x.OwnerId == ownerId);
            if (index >= 0)
            {
                Owners[index] = Owners[index] with { PasswordHash = passwordHash, TokenVersion = Owners[index].TokenVersion + 1 };
                foreach (var token in _refreshTokens.Where(x => x.Value.OwnerId == ownerId).Select(x => x.Key).ToArray())
                    _refreshTokens.Remove(token);
            }
            return Task.CompletedTask;
        }
        public Task RevokeSessionsAsync(Guid ownerId, CancellationToken cancellationToken = default)
        {
            var index = Owners.FindIndex(x => x.OwnerId == ownerId);
            if (index >= 0) Owners[index] = Owners[index] with { TokenVersion = Owners[index].TokenVersion + 1 };
            foreach (var token in _refreshTokens.Where(x => x.Value.OwnerId == ownerId).Select(x => x.Key).ToArray())
                _refreshTokens.Remove(token);
            return Task.CompletedTask;
        }
        public Task CreateRefreshTokenAsync(Guid ownerId, string tokenHash, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default)
        {
            _refreshTokens[tokenHash] = (ownerId, expiresAtUtc);
            return Task.CompletedTask;
        }
        public Task<OwnerAccount?> CreatePasswordResetOtpAsync(string normalizedEmail, string otpHash,
            DateTimeOffset otpExpiresAtUtc, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            var owner = Owners.FirstOrDefault(x => x.NormalizedEmail == normalizedEmail && x.IsActive);
            if (owner is null || _otpLastSentAtUtc > nowUtc.AddSeconds(-60))
                return Task.FromResult<OwnerAccount?>(null);
            _otpHash = otpHash;
            _otpExpiresAtUtc = otpExpiresAtUtc;
            _otpLastSentAtUtc = nowUtc;
            _otpAttempts = 0;
            _resetTokenHash = null;
            return Task.FromResult<OwnerAccount?>(owner);
        }
        public Task<bool> VerifyPasswordResetOtpAsync(string normalizedEmail, string otpHash, string resetTokenHash,
            DateTimeOffset nowUtc, DateTimeOffset resetTokenExpiresAtUtc, CancellationToken cancellationToken = default)
        {
            if (!Owners.Any(x => x.NormalizedEmail == normalizedEmail && x.IsActive) ||
                _otpHash is null || _otpExpiresAtUtc <= nowUtc || _otpAttempts >= 5 || _resetTokenHash is not null)
                return Task.FromResult(false);
            if (!string.Equals(_otpHash, otpHash, StringComparison.Ordinal))
            {
                _otpAttempts++;
                return Task.FromResult(false);
            }
            _resetTokenHash = resetTokenHash;
            _resetTokenExpiresAtUtc = resetTokenExpiresAtUtc;
            return Task.FromResult(true);
        }
        public async Task<bool> CompletePasswordResetAsync(string normalizedEmail, string resetTokenHash, string passwordHash,
            DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            if (_resetTokenHash is null || _resetTokenExpiresAtUtc <= nowUtc ||
                !string.Equals(_resetTokenHash, resetTokenHash, StringComparison.Ordinal))
                return false;
            var owner = Owners.FirstOrDefault(x => x.NormalizedEmail == normalizedEmail && x.IsActive);
            if (owner is null) return false;
            await UpdatePasswordAsync(owner.OwnerId, passwordHash, cancellationToken);
            _otpHash = null;
            _resetTokenHash = null;
            return true;
        }
        public Task<OwnerAccount?> RotateRefreshTokenAsync(string currentTokenHash, string replacementTokenHash, DateTimeOffset replacementExpiresAtUtc, CancellationToken cancellationToken = default)
        {
            if (!_refreshTokens.Remove(currentTokenHash, out var token) || token.ExpiresAtUtc <= DateTimeOffset.UtcNow)
                return Task.FromResult<OwnerAccount?>(null);
            var owner = Owners.FirstOrDefault(x => x.OwnerId == token.OwnerId && x.IsActive);
            if (owner is not null) _refreshTokens[replacementTokenHash] = (owner.OwnerId, replacementExpiresAtUtc);
            return Task.FromResult(owner);
        }
    }
}