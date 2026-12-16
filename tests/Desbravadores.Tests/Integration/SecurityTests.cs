using System.Net;
using System.Net.Http.Headers;
using Desbravadores.Tests.Infrastructure;
using Microsoft.Extensions.Options;

namespace Desbravadores.Tests.Integration;

public class SecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    public static TheoryData<string, string> ProtectedEndpoints => new()
    {
        { "GET", "/api/Usuario/Lideres" },
        { "GET", "/api/Users/Lideres" },
        { "GET", "/api/Users/ListDBVS" },
        { "GET", "/api/Users/Desbravadores" },
        { "GET", "/api/Users/Desbravadores/1" },
        { "PUT", "/api/Usuario" },
        { "PUT", "/api/Usuario/1/role" },
        { "GET", "/api/Unidade" },
        { "GET", "/api/Unidade/UnidadesList" },
        { "POST", "/api/Unidade" },
        { "PUT", "/api/Unidade" },
        { "DELETE", "/api/Unidade/1" },
        { "POST", "/api/Atividade" },
        { "PUT", "/api/Atividade" },
        { "GET", "/api/Atividade/atividadeslider" },
        { "GET", "/api/Atividade/atividadesdesbravador" },
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task Protected_endpoints_return_401_without_a_token(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        var response = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_forged_token_is_rejected()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJVc2VySWQiOiIxIiwicm9sZSI6IkxpZGVyIn0.c2lnbmF0dXJhLWZhbHNh");

        var response = await client.GetAsync("/api/Unidade", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_is_anonymous_and_healthy()
    {
        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("short-secret")]
    public void Startup_fails_with_a_clear_message_when_the_secret_is_missing_or_short(string? secret)
    {
        using var badFactory = new FactoryWithSecret(secret);

        var exception = Assert.Throws<OptionsValidationException>(() => badFactory.CreateClient());

        Assert.Contains("AppSettings:Secret", exception.Message, StringComparison.Ordinal);
    }

    sealed class FactoryWithSecret(string? secret) : ApiFactory
    {
        protected override string? Secret => secret;
    }
}
