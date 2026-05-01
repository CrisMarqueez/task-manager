using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.UseCases.Auth;

public static class RegisterUser
{
    public sealed record Request(string Email, string Password);

    public sealed record Response(Guid UserId, string Email);

    public static async Task<Response> Handle(
        Request request,
        IUserRepository users,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var email = (request.Email ?? "").Trim();
        if (email.Length == 0) throw new ArgumentException("Email is required.", nameof(request));
        if (!email.Contains('@')) throw new ArgumentException("Invalid email.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new ArgumentException("Password must be at least 6 characters long.", nameof(request));

        var existing = await users.GetByEmailAsync(email, cancellationToken);
        if (existing is not null) throw new InvalidOperationException("Email is already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            CreatedAt = timeProvider.GetUtcNow(),
        };

        await users.CreateAsync(user, cancellationToken);
        return new Response(user.Id, user.Email);
    }
}

