using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Identity;

namespace Desbravadores.Tests.Unit;

public class UsuarioPasswordHasherTests
{
    readonly UsuarioPasswordHasher _hasher = new(new PasswordHasher<Usuario>());
    readonly Usuario _user = new() { Id = 1, Email = "a@b.com" };

    [Fact]
    public void Hash_does_not_store_the_plaintext_and_is_salted()
    {
        var first = _hasher.Hash(_user, "minha-senha");
        var second = _hasher.Hash(_user, "minha-senha");

        Assert.DoesNotContain("minha-senha", first, StringComparison.Ordinal);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_a_wrong_one()
    {
        _user.PasswordHash = _hasher.Hash(_user, "minha-senha");

        Assert.Equal(PasswordCheck.Success, _hasher.Verify(_user, "minha-senha"));
        Assert.Equal(PasswordCheck.Failed, _hasher.Verify(_user, "Minha-senha"));
        Assert.Equal(PasswordCheck.Failed, _hasher.Verify(_user, ""));
    }

    [Fact]
    public void Legacy_plaintext_password_is_accepted_once_and_flagged_for_rehash()
    {
        _user.PasswordHash = UsuarioPasswordHasher.LegacyPrefix + "antiga123";

        Assert.Equal(PasswordCheck.SuccessRehashNeeded, _hasher.Verify(_user, "antiga123"));
        Assert.Equal(PasswordCheck.Failed, _hasher.Verify(_user, "antiga1234"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-valid-hash")]
    [InlineData("plaintext-without-legacy-prefix")]
    public void Missing_or_malformed_hashes_never_authenticate(string? stored)
    {
        _user.PasswordHash = stored;

        Assert.Equal(PasswordCheck.Failed, _hasher.Verify(_user, stored ?? "x"));
    }
}
