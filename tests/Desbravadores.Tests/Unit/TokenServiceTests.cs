using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Desbravadores.Tests.Unit;

public class TokenServiceTests
{
    static readonly JwtSettings Settings = new() { Secret = new string('k', 48), ExpirationHours = 8 };

    [Fact]
    public async Task Token_is_signed_and_carries_id_role_score_and_level()
    {
        var service = new TokenService(Options.Create(Settings), TimeProvider.System);
        var user = new Usuario { Id = 42, Name = "Ana", Email = "ana@x.com", Role = Usuario.Roles.Lider, Score = 7, Nivel = 3 };

        var token = service.CreateToken(user);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, TokenService.CreateValidationParameters(Settings));

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal("42", result.ClaimsIdentity.FindFirst(TokenService.UserIdClaim)?.Value);
        Assert.Equal("Lider", result.ClaimsIdentity.FindFirst(TokenService.RoleClaim)?.Value);
        Assert.Equal("7", result.ClaimsIdentity.FindFirst("Score")?.Value);
        Assert.Equal("3", result.ClaimsIdentity.FindFirst("Nivel")?.Value);
    }

    [Fact]
    public async Task Token_signed_with_another_secret_is_rejected()
    {
        var token = new TokenService(Options.Create(Settings), TimeProvider.System).CreateToken(new Usuario { Id = 1 });
        var other = new JwtSettings { Secret = new string('z', 48) };

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, TokenService.CreateValidationParameters(other));

        Assert.False(result.IsValid);
    }
}
