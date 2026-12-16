using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Desbravadores.Tests.Infrastructure;

public static class ApiClientExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string UniqueEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@teste.com";

    public static Task<HttpResponseMessage> RegisterAsync(
        this HttpClient client, string email, string password = "senha-forte-123", int? role = null, string name = "Desbravador Teste") =>
        client.PostAsJsonAsync("/api/Usuario/register", new { name, email, password, yearOfBirth = 2008, role });

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password = "senha-forte-123") =>
        client.PostAsJsonAsync("/api/Usuario/authenticate", new { email, password });

    /// <summary>Logs in and returns a client that sends the JWT.</summary>
    public static async Task<HttpClient> AuthenticateAsync(this HttpClient client, string email, string password = "senha-forte-123")
    {
        var response = await client.LoginAsync(email, password);
        response.EnsureSuccessStatusCode();
        var body = await response.ReadJsonAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body["jwt"]!.GetValue<string>());
        return client;
    }

    public static async Task<JsonNode> ReadJsonAsync(this HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
}
