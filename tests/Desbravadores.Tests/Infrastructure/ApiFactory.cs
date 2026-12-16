using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Desbravadores.Tests.Infrastructure;

/// <summary>
/// Runs the real API in memory with SQLite in-memory instead of SQL Server.
/// Each factory instance owns its own database.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string TestSecret = "test-secret-with-more-than-32-bytes-0123456789";

    readonly SqliteConnection _connection = new("DataSource=:memory:");

    /// <summary>Value used for AppSettings:Secret; override to test startup validation.</summary>
    protected virtual string? Secret => TestSecret;

    public ApiFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("AppSettings:Secret", Secret ?? string.Empty);
        builder.UseSetting("ConnectionStrings:DefaultConnection", "not-used-in-tests");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore.HttpsPolicy", "Error");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<DataContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DataContext>>();
            services.AddDbContext<DataContext>(o => o.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<DataContext>().Database.EnsureCreated();
        return host;
    }

    /// <summary>Inserts a user directly in the database (e.g. the first Lider).</summary>
    public async Task<Usuario> CreateUserAsync(string email, string password, Usuario.Roles role, string name = "Teste")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IUsuarioPasswordHasher>();

        var user = new Usuario { Name = name, Email = email, Role = role, YearOfBirth = 2005 };
        user.PasswordHash = hasher.Hash(user, password);
        db.Usuarios.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<T> WithDbAsync<T>(Func<DataContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<DataContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
