using System.Security.Claims;
using Desbravadores.models;
using Desbravadores.Security;

namespace Desbravadores.Tests.Unit;

public class RoleRulesTests
{
    static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    static ClaimsPrincipal Authenticated(int id, Usuario.Roles role) => new(new ClaimsIdentity(
        [new Claim(TokenService.UserIdClaim, id.ToString()), new Claim(TokenService.RoleClaim, role.ToString())],
        authenticationType: "Test",
        nameType: TokenService.NameClaim,
        roleType: TokenService.RoleClaim));

    [Theory]
    [InlineData(null)]
    [InlineData(Usuario.Roles.Desbravador)]
    [InlineData(Usuario.Roles.Lider)]
    public void Anonymous_registration_always_creates_a_Desbravador(Usuario.Roles? requested)
    {
        Assert.Equal(Usuario.Roles.Desbravador, RoleRules.RoleForNewUser(Anonymous(), requested));
    }

    [Fact]
    public void A_Desbravador_cannot_create_a_Lider()
    {
        var caller = Authenticated(5, Usuario.Roles.Desbravador);

        Assert.Equal(Usuario.Roles.Desbravador, RoleRules.RoleForNewUser(caller, Usuario.Roles.Lider));
    }

    [Fact]
    public void A_Lider_can_create_a_Lider()
    {
        var caller = Authenticated(1, Usuario.Roles.Lider);

        Assert.Equal(Usuario.Roles.Lider, RoleRules.RoleForNewUser(caller, Usuario.Roles.Lider));
        Assert.Equal(Usuario.Roles.Desbravador, RoleRules.RoleForNewUser(caller, null));
    }

    [Fact]
    public void Only_a_Lider_can_change_roles_and_never_their_own()
    {
        Assert.True(RoleRules.CanChangeRole(Authenticated(1, Usuario.Roles.Lider), targetUserId: 2));
        Assert.False(RoleRules.CanChangeRole(Authenticated(1, Usuario.Roles.Lider), targetUserId: 1));
        Assert.False(RoleRules.CanChangeRole(Authenticated(2, Usuario.Roles.Desbravador), targetUserId: 3));
        Assert.False(RoleRules.CanChangeRole(Anonymous(), targetUserId: 3));
    }
}
