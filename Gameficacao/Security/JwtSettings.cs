using System.Text;
using Microsoft.Extensions.Options;

namespace Desbravadores.Security;

/// <summary>
/// JWT signing settings, bound from the <c>AppSettings</c> configuration section.
/// The secret is never stored in appsettings.json: it comes from user-secrets or the
/// <c>AppSettings__Secret</c> environment variable.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "AppSettings";

    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    public const int MinimumSecretBytes = 32;

    public string? Secret { get; set; }

    public int ExpirationHours { get; set; } = 8;

    public byte[] GetSigningKey() => Encoding.UTF8.GetBytes(Secret ?? string.Empty);
}

public sealed class JwtSettingsValidator : IValidateOptions<JwtSettings>
{
    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.Secret))
        {
            return ValidateOptionsResult.Fail(
                "AppSettings:Secret is not configured. Set it with " +
                "`dotnet user-secrets set \"AppSettings:Secret\" \"<random string>\"` (in Gameficacao/) " +
                "or the AppSettings__Secret environment variable. It must be at least " +
                $"{JwtSettings.MinimumSecretBytes} bytes long.");
        }

        var length = Encoding.UTF8.GetByteCount(options.Secret);
        if (length < JwtSettings.MinimumSecretBytes)
        {
            return ValidateOptionsResult.Fail(
                $"AppSettings:Secret is too short ({length} bytes). HMAC-SHA256 requires at least " +
                $"{JwtSettings.MinimumSecretBytes} bytes; generate one with `openssl rand -base64 48`.");
        }

        if (options.ExpirationHours <= 0)
        {
            return ValidateOptionsResult.Fail("AppSettings:ExpirationHours must be greater than zero.");
        }

        return ValidateOptionsResult.Success;
    }
}
