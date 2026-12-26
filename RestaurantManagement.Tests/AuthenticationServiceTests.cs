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

        var result = await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "+91 9876543210", ValidPassword),
            CancellationToken.None);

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
    [InlineData("Faizan Ali", "faizan@example.com", "9876543210", "weak")]
    public async Task RegisterOwnerAsync_RejectsInvalidOwnerFields(
        string fullName, string email, string mobile, string password)
    {
        var service = CreateService(new FakeOwnerAccountRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.RegisterOwnerAsync(
            new RegisterOwnerRequest(fullName, email, mobile, password), CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_AcceptsEmailAndMobile_AndRejectsWrongPassword()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "+91 9876543210", ValidPassword),
            CancellationToken.None);

        var emailLogin = await service.LoginAsync("FAIZAN@example.com", ValidPassword, CancellationToken.None);
        var mobileLogin = await service.LoginAsync("9876543210", ValidPassword, CancellationToken.None);
        var invalidLogin = await service.LoginAsync("faizan@example.com", "WrongPass1!", CancellationToken.None);

        Assert.NotNull(emailLogin);
        Assert.NotNull(mobileLogin);
        Assert.Null(invalidLogin);
    }

    [Fact]
    public async Task ChangePasswordAsync_RequiresCurrentPasswordAndUpdatesHash()
    {
        var repository = new FakeOwnerAccountRepository();
        var service = CreateService(repository);
        var registration = await service.RegisterOwnerAsync(
            new RegisterOwnerRequest("Faizan Ali", "faizan@example.com", "9876543210", ValidPassword),
            CancellationToken.None);
        var ownerId = registration.User.OwnerId;

        await service.ChangePasswordAsync(ownerId,
            new ChangePasswordRequest("faizan@example.com", ValidPassword, "NewStrongPass2!", "NewStrongPass2!"),
            CancellationToken.None);

        Assert.NotNull(await service.LoginAsync("faizan@example.com", "NewStrongPass2!", CancellationToken.None));
        Assert.Null(await service.LoginAsync("faizan@example.com", ValidPassword, CancellationToken.None));
    }

    private static AuthenticationService CreateService(FakeOwnerAccountRepository repository)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Authentication:JwtSigningKey"] = new string('K', 64),
            ["Authentication:Issuer"] = "SwapDigit.Tests",
            ["Authentication:Audience"] = "SwapDigit.Tests.Client"
        };
        return new AuthenticationService(repository, new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }

    private sealed class FakeOwnerAccountRepository : IOwnerAccountRepository
    {
        public List<OwnerAccount> Owners { get; } = [];

        public Task CreateAsync(OwnerAccount owner, CancellationToken cancellationToken = default)
        {
            Owners.Add(owner);
            return Task.CompletedTask;
        }

        public Task<OwnerAccount?> GetByIdentifierAsync(string normalizedIdentifier, CancellationToken cancellationToken = default) =>
            Task.FromResult(Owners.FirstOrDefault(x =>
                x.NormalizedEmail == normalizedIdentifier || x.NormalizedMobileNumber == normalizedIdentifier));

        public Task<OwnerAccount?> GetByIdAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Owners.FirstOrDefault(x => x.OwnerId == ownerId));

        public Task UpdatePasswordAsync(Guid ownerId, string passwordHash, CancellationToken cancellationToken = default)
        {
            var index = Owners.FindIndex(x => x.OwnerId == ownerId);
            if (index >= 0) Owners[index] = Owners[index] with { PasswordHash = passwordHash };
            return Task.CompletedTask;
        }
    }
}
