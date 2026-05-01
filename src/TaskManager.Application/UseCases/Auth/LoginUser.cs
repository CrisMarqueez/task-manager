using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;

namespace TaskManager.Application.UseCases.Auth;

public static class LoginUser
{
    public sealed record Request(string Email, string Password);

    public sealed record Response(string AccessToken);

    public static async Task<Response> Handle(
        Request request,
        IUserRepository users,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        CancellationToken cancellationToken)
    {
        var email = (request.Email ?? "").Trim();
        if (email.Length == 0) throw new ArgumentException("Email is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Password)) throw new ArgumentException("Password is required.", nameof(request));

        var user = await users.GetByEmailAsync(email, cancellationToken);
        if (user is null) throw new InvalidOperationException("Invalid credentials.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new InvalidOperationException("Invalid credentials.");

        return new Response(tokenService.CreateToken(user.Id, user.Email));
    }
}

