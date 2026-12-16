using System.Security.Cryptography;
using System.Text;
using Desbravadores.models;
using Microsoft.AspNetCore.Identity;

namespace Desbravadores.Security;

public enum PasswordCheck
{
    Failed,
    Success,

    /// <summary>The password is correct but stored in a legacy/outdated format and must be re-hashed.</summary>
    SuccessRehashNeeded,
}

public interface IUsuarioPasswordHasher
{
    string Hash(Usuario user, string password);

    PasswordCheck Verify(Usuario user, string password);
}

/// <summary>
/// Hashes passwords with ASP.NET Core Identity's <see cref="PasswordHasher{TUser}"/>
/// (PBKDF2-HMAC-SHA512, salted, 100k iterations).
/// <para>
/// Passwords created before hashing existed were stored in plaintext. The
/// <c>HashPasswords</c> migration prefixes those rows with <see cref="LegacyPrefix"/>;
/// they are accepted once, compared in constant time, and re-hashed on the next successful login.
/// </para>
/// </summary>
public sealed class UsuarioPasswordHasher(IPasswordHasher<Usuario> inner) : IUsuarioPasswordHasher
{
    public const string LegacyPrefix = "legacy:";

    public string Hash(Usuario user, string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return inner.HashPassword(user, password);
    }

    public PasswordCheck Verify(Usuario user, string password)
    {
        var stored = user.PasswordHash;
        if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(password))
        {
            return PasswordCheck.Failed;
        }

        if (stored.StartsWith(LegacyPrefix, StringComparison.Ordinal))
        {
            var expected = Encoding.UTF8.GetBytes(stored[LegacyPrefix.Length..]);
            var actual = Encoding.UTF8.GetBytes(password);
            return CryptographicOperations.FixedTimeEquals(expected, actual)
                ? PasswordCheck.SuccessRehashNeeded
                : PasswordCheck.Failed;
        }

        try
        {
            return inner.VerifyHashedPassword(user, stored, password) switch
            {
                PasswordVerificationResult.Success => PasswordCheck.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
                _ => PasswordCheck.Failed,
            };
        }
        catch (FormatException)
        {
            // Not a valid hash (corrupted or unexpected format): never authenticate.
            return PasswordCheck.Failed;
        }
    }
}
