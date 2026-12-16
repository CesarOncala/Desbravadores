using System.Globalization;
using System.Security.Claims;

namespace Desbravadores.Security;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the authenticated user, taken from the <c>UserId</c> claim.</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(TokenService.UserIdClaim)?.Value;
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : throw new InvalidOperationException("The authenticated user has no valid UserId claim.");
    }

    public static bool IsLider(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.IsInRole(AppRoles.Lider);
}
