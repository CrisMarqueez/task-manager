using System.Text.RegularExpressions;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Tests.TaskManager.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasherTests
{
    [Fact]
    public void Hash_ReturnsExpectedFormat()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("secret123");

        Assert.Matches(new Regex(@"^PBKDF2\$\d+\$[^$]+\$[^$]+$"), hash);
    }

    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("secret123");

        Assert.True(hasher.Verify("secret123", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPassword()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("secret123");

        Assert.False(hasher.Verify("wrong", hash));
    }

    [Theory]
    [InlineData(null, "PBKDF2$1$AA==$AA==")]
    [InlineData("", "PBKDF2$1$AA==$AA==")]
    [InlineData("x", null)]
    [InlineData("x", "")]
    public void Verify_ReturnsFalse_ForMissingInputs(string? password, string? passwordHash)
    {
        var hasher = new Pbkdf2PasswordHasher();
        Assert.False(hasher.Verify(password ?? "", passwordHash ?? ""));
    }

    [Theory]
    [InlineData("not-a-hash")]
    [InlineData("PBKDF2$not-int$AA==$AA==")]
    [InlineData("OTHER$120000$AA==$AA==")]
    [InlineData("PBKDF2$120000$badb64$AA==")]
    [InlineData("PBKDF2$120000$AA==$badb64")]
    public void Verify_ReturnsFalse_ForInvalidHash(string passwordHash)
    {
        var hasher = new Pbkdf2PasswordHasher();
        Assert.False(hasher.Verify("secret123", passwordHash));
    }
}

