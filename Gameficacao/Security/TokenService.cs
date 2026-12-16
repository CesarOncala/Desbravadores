using System.Globalization;
using System.Security.Claims;
using Desbravadores.models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Desbravadores.Security;

public interface ITokenService
{
    string CreateToken(Usuario user);
}

public sealed class TokenService(IOptions<JwtSettings> settings, TimeProvider timeProvider) : ITokenService
{
    public const string UserIdClaim = "UserId";
    public const string RoleClaim = "role";
    public const string NameClaim = "name";

    public string CreateToken(Usuario user)
    {
        var jwt = settings.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var id = user.Id.ToString(CultureInfo.InvariantCulture);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, id),
                new Claim(UserIdClaim, id),
                new Claim(NameClaim, user.Name ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim(RoleClaim, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Birthdate, user.YearOfBirth.ToString(CultureInfo.InvariantCulture)),
                new Claim("Nivel", user.Nivel.ToString(CultureInfo.InvariantCulture)),
                new Claim("Score", user.Score.ToString(CultureInfo.InvariantCulture)),
            ]),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddHours(jwt.ExpirationHours),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(jwt.GetSigningKey()), SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public static TokenValidationParameters CreateValidationParameters(JwtSettings jwt) => new()
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(jwt.GetSigningKey()),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RoleClaimType = RoleClaim,
        NameClaimType = NameClaim,
        ClockSkew = TimeSpan.FromMinutes(1),
    };
}
