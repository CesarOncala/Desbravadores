using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Desbravadores.Tests.Unit;

public sealed class LiderBootstrapperTests : IDisposable
{
    readonly SqliteConnection _connection = new("DataSource=:memory:");
    readonly DataContext _db;
    readonly UsuarioPasswordHasher _hasher = new(new PasswordHasher<Usuario>());

    public LiderBootstrapperTests()
    {
        _connection.Open();
        _db = new DataContext(new DbContextOptionsBuilder<DataContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
    }

    static BootstrapLiderSettings Settings(string email = "lider@clube.com") =>
        new() { Name = "Líder", Email = email, Password = "senha-do-lider" };

    Task<bool> Run(BootstrapLiderSettings settings) =>
        LiderBootstrapper.EnsureLiderAsync(_db, _hasher, settings, NullLogger.Instance, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Creates_a_hashed_Lider_when_none_exists()
    {
        Assert.True(await Run(Settings()));

        var lider = await _db.Usuarios.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(Usuario.Roles.Lider, lider.Role);
        Assert.Equal(PasswordCheck.Success, _hasher.Verify(lider, "senha-do-lider"));
    }

    [Fact]
    public async Task Does_nothing_when_a_Lider_already_exists_or_settings_are_missing()
    {
        Assert.False(await Run(new BootstrapLiderSettings()));
        Assert.True(await Run(Settings()));
        Assert.False(await Run(Settings("outro@clube.com")));

        Assert.Equal(1, await _db.Usuarios.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Never_promotes_an_existing_account_with_the_same_email()
    {
        _db.Usuarios.Add(new Usuario { Email = "lider@clube.com", Role = Usuario.Roles.Desbravador, PasswordHash = "x" });
        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.False(await Run(Settings()));
        Assert.False(await _db.Usuarios.AnyAsync(u => u.Role == Usuario.Roles.Lider, TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
