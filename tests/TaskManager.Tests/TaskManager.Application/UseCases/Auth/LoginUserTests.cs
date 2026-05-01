using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Application.UseCases.Auth;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Auth;

public sealed class LoginUserTests
{
    [Fact]
    public async Task Handle_ReturnsAccessToken_WhenCredentialsAreValid()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var tokenService = new FakeTokenService();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "demo@demo.com",
            PasswordHash = hasher.Hash("secret123"),
            CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
        };
        await users.CreateAsync(user, CancellationToken.None);

        var result = await LoginUser.Handle(
            new LoginUser.Request("demo@demo.com", "secret123"),
            users,
            hasher,
            tokenService,
            CancellationToken.None);

        Assert.Equal($"TOKEN({user.Id},{user.Email})", result.AccessToken);
    }

    [Fact]
    public async Task Handle_Throws_WhenEmailIsEmpty()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var tokenService = new FakeTokenService();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            LoginUser.Handle(
                new LoginUser.Request("", "secret123"),
                users,
                hasher,
                tokenService,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenPasswordIsEmpty()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var tokenService = new FakeTokenService();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            LoginUser.Handle(
                new LoginUser.Request("demo@demo.com", ""),
                users,
                hasher,
                tokenService,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenUserDoesNotExist()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var tokenService = new FakeTokenService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            LoginUser.Handle(
                new LoginUser.Request("demo@demo.com", "secret123"),
                users,
                hasher,
                tokenService,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenPasswordDoesNotMatch()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var tokenService = new FakeTokenService();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "demo@demo.com",
            PasswordHash = hasher.Hash("secret123"),
            CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
        };
        await users.CreateAsync(user, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            LoginUser.Handle(
                new LoginUser.Request("demo@demo.com", "wrong"),
                users,
                hasher,
                tokenService,
                CancellationToken.None));
    }

    private sealed class FakeUsersRepository : IUserRepository
    {
        private readonly Dictionary<string, User> _byEmail = new(StringComparer.OrdinalIgnoreCase);

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        {
            _byEmail.TryGetValue(email, out var user);
            return Task.FromResult(user);
        }

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<User?>(null);

        public Task CreateAsync(User user, CancellationToken cancellationToken)
        {
            _byEmail[user.Email] = user;
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"HASH({password})";
        public bool Verify(string password, string passwordHash) => passwordHash == Hash(password);
    }

    private sealed class FakeTokenService : ITokenService
    {
        public string CreateToken(Guid userId, string email) => $"TOKEN({userId},{email})";
    }
}

