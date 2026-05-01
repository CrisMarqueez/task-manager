using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Application.UseCases.Auth;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Auth;

public sealed class RegisterUserTests
{
    [Fact]
    public async Task Handle_CreatesUser_WhenEmailIsNew()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        var result = await RegisterUser.Handle(
            new RegisterUser.Request("demo@demo.com", "secret123"),
            users,
            hasher,
            time,
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result.UserId);
        Assert.Equal("demo@demo.com", result.Email);

        var saved = await users.GetByEmailAsync("demo@demo.com", CancellationToken.None);
        Assert.NotNull(saved);
        Assert.Equal(result.UserId, saved!.Id);
        Assert.Equal("HASH(secret123)", saved.PasswordHash);
        Assert.Equal(time.Now, saved.CreatedAt);
    }

    [Fact]
    public async Task Handle_Throws_WhenEmailAlreadyExists()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        await RegisterUser.Handle(
            new RegisterUser.Request("demo@demo.com", "secret123"),
            users,
            hasher,
            time,
            CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RegisterUser.Handle(
                new RegisterUser.Request("demo@demo.com", "another123"),
                users,
                hasher,
                time,
                CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_Throws_WhenEmailIsEmpty(string email)
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            RegisterUser.Handle(
                new RegisterUser.Request(email, "secret123"),
                users,
                hasher,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenEmailIsInvalid()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            RegisterUser.Handle(
                new RegisterUser.Request("invalid-email", "secret123"),
                users,
                hasher,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenPasswordTooShort()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            RegisterUser.Handle(
                new RegisterUser.Request("demo@demo.com", "12345"),
                users,
                hasher,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_TrimsEmail()
    {
        var users = new FakeUsersRepository();
        var hasher = new FakePasswordHasher();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        var result = await RegisterUser.Handle(
            new RegisterUser.Request("  demo@demo.com  ", "secret123"),
            users,
            hasher,
            time,
            CancellationToken.None);

        Assert.Equal("demo@demo.com", result.Email);
    }

    private sealed class FakeUsersRepository : IUserRepository
    {
        private readonly Dictionary<string, User> _byEmail = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Guid, User> _byId = new();

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
        {
            _byEmail.TryGetValue(email, out var user);
            return Task.FromResult(user);
        }

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            _byId.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }

        public Task CreateAsync(User user, CancellationToken cancellationToken)
        {
            _byEmail.Add(user.Email, user);
            _byId.Add(user.Id, user);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"HASH({password})";
        public bool Verify(string password, string passwordHash) => passwordHash == Hash(password);
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

