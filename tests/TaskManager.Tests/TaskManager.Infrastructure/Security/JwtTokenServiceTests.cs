using System.IdentityModel.Tokens.Jwt;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Tests.TaskManager.Infrastructure.Security;

public sealed class JwtTokenServiceTests
{
    [Fact]
    public void CreateToken_ContainsSubAndEmailClaims_AndHasExpiry()
    {
        var options = new JwtOptions
        {
            Issuer = "issuer",
            Audience = "aud",
            SigningKey = "dev-only-change-me-dev-only-change-me-dev-only-change-me",
        };
        var now = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero);
        var time = new FakeTimeProvider(now);

        var service = new JwtTokenService(options, time);

        var userId = Guid.NewGuid();
        var email = "demo@demo.com";
        var token = service.CreateToken(userId, email);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("issuer", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "aud");

        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == userId.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == email);

        Assert.Equal(now.UtcDateTime, jwt.ValidFrom);
        Assert.Equal(now.AddHours(8).UtcDateTime, jwt.ValidTo);
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

