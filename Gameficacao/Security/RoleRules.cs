using System.Security.Claims;
using Desbravadores.models;

namespace Desbravadores.Security;

/// <summary>Authorization rules for roles that go beyond a simple <c>[Authorize(Roles = ...)]</c>.</summary>
public static class RoleRules
{
    /// <summary>
    /// Role given to a newly registered user. Self-registration always creates a Desbravador;
    /// only an authenticated Lider may register someone directly with another role.
    /// </summary>
    public static Usuario.Roles RoleForNewUser(ClaimsPrincipal caller, Usuario.Roles? requested) =>
        requested is { } role && caller.IsLider() ? role : Usuario.Roles.Desbravador;

    /// <summary>
    /// Only a Lider may change roles (promote or demote), and never their own role, so the
    /// club cannot lose its last leader by accident.
    /// </summary>
    public static bool CanChangeRole(ClaimsPrincipal caller, int targetUserId) =>
        caller.IsLider() && caller.GetUserId() != targetUserId;
}
