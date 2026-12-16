using Desbravadores.Security;

namespace Desbravadores.Tests.Unit;

public class JwtSettingsValidatorTests
{
    readonly JwtSettingsValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_secret_fails_with_instructions(string? secret)
    {
        var result = _validator.Validate(null, new JwtSettings { Secret = secret });

        Assert.True(result.Failed);
        Assert.Contains("user-secrets", result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains("AppSettings__Secret", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Secret_shorter_than_32_bytes_fails()
    {
        var result = _validator.Validate(null, new JwtSettings { Secret = new string('a', 31) });

        Assert.True(result.Failed);
        Assert.Contains("too short", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Secret_of_32_bytes_or_more_succeeds()
    {
        Assert.True(_validator.Validate(null, new JwtSettings { Secret = new string('a', 32) }).Succeeded);
    }
}
