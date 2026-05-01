using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Application.UseCases.Auth;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        [FromServices] IUserRepository users,
        [FromServices] IPasswordHasher passwordHasher,
        [FromServices] TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var result = await RegisterUser.Handle(
            new RegisterUser.Request(request.Email, request.Password),
            users,
            passwordHasher,
            timeProvider,
            cancellationToken);

        return Ok(new { result.UserId, result.Email });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        [FromServices] IUserRepository users,
        [FromServices] IPasswordHasher passwordHasher,
        [FromServices] ITokenService tokenService,
        CancellationToken cancellationToken)
    {
        var result = await LoginUser.Handle(
            new LoginUser.Request(request.Email, request.Password),
            users,
            passwordHasher,
            tokenService,
            cancellationToken);

        return Ok(new { access_token = result.AccessToken });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email);
        return Ok(new { user_id = userId, email });
    }

    public sealed record RegisterRequest(string Email, string Password);
    public sealed record LoginRequest(string Email, string Password);
}

