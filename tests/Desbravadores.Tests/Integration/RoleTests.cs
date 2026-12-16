using System.Net;
using System.Net.Http.Json;
using Desbravadores.models;
using Desbravadores.Tests.Infrastructure;

namespace Desbravadores.Tests.Integration;

public class RoleTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    async Task<(HttpClient Client, int Id)> LiderAsync()
    {
        var email = ApiClientExtensions.UniqueEmail("lider");
        var lider = await factory.CreateUserAsync(email, "senha-forte-123", Usuario.Roles.Lider, "Líder");
        return (await factory.CreateClient().AuthenticateAsync(email), lider.Id);
    }

    async Task<(HttpClient Client, int Id)> DesbravadorAsync()
    {
        var email = ApiClientExtensions.UniqueEmail("dbv");
        var response = await factory.CreateClient().RegisterAsync(email);
        var id = (await response.ReadJsonAsync())["id"]!.GetValue<int>();
        return (await factory.CreateClient().AuthenticateAsync(email), id);
    }

    [Fact]
    public async Task A_Desbravador_cannot_create_a_Lider_through_register()
    {
        var (desbravador, _) = await DesbravadorAsync();

        var response = await desbravador.RegisterAsync(ApiClientExtensions.UniqueEmail(), role: (int)Usuario.Roles.Lider);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal((int)Usuario.Roles.Desbravador, (await response.ReadJsonAsync())["role"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_Desbravador_cannot_promote_anyone()
    {
        var (desbravador, selfId) = await DesbravadorAsync();
        var (_, otherId) = await DesbravadorAsync();

        foreach (var id in new[] { selfId, otherId })
        {
            var response = await desbravador.PutAsJsonAsync($"/api/Usuario/{id}/role", new { role = 1 }, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task A_Lider_can_register_a_Lider_and_promote_a_Desbravador()
    {
        var (lider, _) = await LiderAsync();
        var (_, desbravadorId) = await DesbravadorAsync();

        var created = await lider.RegisterAsync(ApiClientExtensions.UniqueEmail(), role: (int)Usuario.Roles.Lider);
        var promoted = await lider.PutAsJsonAsync($"/api/Users/{desbravadorId}/role", new { role = 1 }, TestContext.Current.CancellationToken);

        Assert.Equal((int)Usuario.Roles.Lider, (await created.ReadJsonAsync())["role"]!.GetValue<int>());
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal((int)Usuario.Roles.Lider, (await promoted.ReadJsonAsync())["role"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_Lider_cannot_change_their_own_role()
    {
        var (lider, liderId) = await LiderAsync();

        var response = await lider.PutAsJsonAsync($"/api/Usuario/{liderId}/role", new { role = 0 }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Leader_only_listing_is_forbidden_for_a_Desbravador()
    {
        var (desbravador, _) = await DesbravadorAsync();

        var response = await desbravador.GetAsync("/api/Users/ListDBVS", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_Lider_sets_score_and_level_but_not_the_role_through_PUT()
    {
        var (lider, _) = await LiderAsync();
        var (_, desbravadorId) = await DesbravadorAsync();

        var response = await lider.PutAsJsonAsync("/api/Users",
            new { id = desbravadorId, name = "Atualizado", score = 15, nivel = 2, role = 1 },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(15, body["score"]!.GetValue<int>());
        Assert.Equal(2, body["nivel"]!.GetValue<int>());
        Assert.Equal((int)Usuario.Roles.Desbravador, body["role"]!.GetValue<int>());
    }

    [Fact]
    public async Task Level_outside_the_six_classes_is_rejected()
    {
        var (lider, _) = await LiderAsync();
        var (_, desbravadorId) = await DesbravadorAsync();

        var response = await lider.PutAsJsonAsync("/api/Usuario", new { id = desbravadorId, nivel = 7 }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
