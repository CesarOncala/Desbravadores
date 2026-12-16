using Desbravadores.models;

namespace Desbravadores.Security;

/// <summary>Role names used in JWT claims and <c>[Authorize(Roles = ...)]</c>.</summary>
public static class AppRoles
{
    public const string Lider = nameof(Usuario.Roles.Lider);
    public const string Desbravador = nameof(Usuario.Roles.Desbravador);
    public const string Todos = Lider + "," + Desbravador;
}
