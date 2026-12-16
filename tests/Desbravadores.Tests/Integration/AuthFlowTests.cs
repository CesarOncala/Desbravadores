using System.Net;
using System.Net.Http.Json;
using Desbravadores.models;
using Desbravadores.Security;
using Desbravadores.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Tests.Integration;

public class AuthFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Register_then_login_returns_a_jwt_and_never_the_password()
    {
        var client = factory.CreateClient();
        var email = ApiClientExtensions.UniqueEmail();

        var register = await client.RegisterAsync(email);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var registered = await register.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var login = await client.LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.ReadJsonAsync();

        Assert.False(string.IsNullOrWhiteSpace(body["jwt"]?.GetValue<string>()));
        Assert.Equal(email, body["user"]!["email"]!.GetValue<string>());
        foreach (var json in new[] { registered, body.ToJsonString() })
        {
            Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("senha-forte-123", json, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Password_is_stored_hashed()
    {
        var email = ApiClientExtensions.UniqueEmail();
        await factory.CreateClient().RegisterAsync(email);

        var stored = await factory.WithDbAsync(db => db.Usuarios.Where(u => u.Email == email).Select(u => u.PasswordHash).SingleAsync());

        Assert.NotNull(stored);
        Assert.NotEqual("senha-forte-123", stored);
        Assert.DoesNotContain("senha-forte-123", stored, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Anonymous_registration_ignores_the_requested_Lider_role()
    {
        var response = await factory.CreateClient().RegisterAsync(ApiClientExtensions.UniqueEmail(), role: (int)Usuario.Roles.Lider);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal((int)Usuario.Roles.Desbravador, (await response.ReadJsonAsync())["role"]!.GetValue<int>());
    }

    [Fact]
    public async Task Wrong_password_returns_401_with_a_message()
    {
        var client = factory.CreateClient();
        var email = ApiClientExtensions.UniqueEmail();
        await client.RegisterAsync(email);

        var response = await client.LoginAsync(email, "senha-errada");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("Email ou senha inválidos!", body["message"]!.GetValue<string>());
        Assert.Null(body["jwt"]);
    }

    [Fact]
    public async Task Duplicate_email_is_rejected_case_insensitively()
    {
        var client = factory.CreateClient();
        var email = ApiClientExtensions.UniqueEmail();
        await client.RegisterAsync(email);

        var response = await client.RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False((await response.ReadJsonAsync())["sucess"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Invalid_registration_returns_validation_problem_with_message()
    {
        var response = await factory.CreateClient().RegisterAsync(ApiClientExtensions.UniqueEmail(), password: "123");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("senha", (await response.ReadJsonAsync())["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Legacy_plaintext_password_logs_in_once_and_is_rehashed()
    {
        var email = ApiClientExtensions.UniqueEmail("legacy");
        await factory.WithDbAsync(async db =>
        {
            db.Usuarios.Add(new Usuario { Name = "Antigo", Email = email, PasswordHash = UsuarioPasswordHasher.LegacyPrefix + "antiga123" });
            return await db.SaveChangesAsync();
        });

        var response = await factory.CreateClient().LoginAsync(email, "antiga123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await factory.WithDbAsync(db => db.Usuarios.Where(u => u.Email == email).Select(u => u.PasswordHash).SingleAsync());
        Assert.DoesNotContain("antiga123", stored!, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().LoginAsync(email, "antiga123")).StatusCode);
    }

    [Theory]
    [InlineData("/api/Usuario")]
    [InlineData("/api/Users")]
    public async Task Canonical_and_legacy_routes_both_work(string baseRoute)
    {
        var client = factory.CreateClient();
        var email = ApiClientExtensions.UniqueEmail();

        var register = await client.PostAsJsonAsync($"{baseRoute}/register",
            new { name = "Rota", email, password = "senha-forte-123", yearOfBirth = "2008" },
            TestContext.Current.CancellationToken);
        var login = await client.PostAsJsonAsync($"{baseRoute}/authenticate",
            new { email, password = "senha-forte-123" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }
}
