using Desbravadores.Data;
using Desbravadores.models;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Security;

/// <summary>
/// Optional first-leader seed. Because registration always creates a Desbravador, a fresh
/// database needs one Lider to promote everybody else. Configure <c>BootstrapLider:Name</c>,
/// <c>BootstrapLider:Email</c> and <c>BootstrapLider:Password</c> (user-secrets or environment
/// variables) and the leader is created at startup when no Lider exists yet.
/// </summary>
public sealed class BootstrapLiderSettings
{
    public const string SectionName = "BootstrapLider";

    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);
}

public static class LiderBootstrapper
{
    public static async Task<bool> EnsureLiderAsync(
        DataContext db,
        IUsuarioPasswordHasher hasher,
        BootstrapLiderSettings settings,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!settings.IsConfigured)
            return false;

        if (await db.Usuarios.AnyAsync(u => u.Role == Usuario.Roles.Lider, cancellationToken))
            return false;

        var email = settings.Email!.Trim();
        var normalized = email.ToUpperInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Email!.Trim().ToUpper() == normalized, cancellationToken))
        {
            // Never promote an existing account: whoever registered that email chose its password.
            logger.LogWarning("BootstrapLider skipped: the email {Email} is already registered.", email);
            return false;
        }

        var lider = new Usuario
        {
            Name = string.IsNullOrWhiteSpace(settings.Name) ? "Líder" : settings.Name.Trim(),
            Email = email,
            Role = Usuario.Roles.Lider,
            YearOfBirth = 2000,
        };
        lider.PasswordHash = hasher.Hash(lider, settings.Password!);

        db.Usuarios.Add(lider);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("BootstrapLider created the first leader account ({Email}).", email);
        return true;
    }
}
