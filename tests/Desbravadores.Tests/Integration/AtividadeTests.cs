using System.Net;
using System.Net.Http.Json;
using Desbravadores.models;
using Desbravadores.Tests.Infrastructure;

namespace Desbravadores.Tests.Integration;

public class AtividadeTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    sealed record Cenario(HttpClient Lider, HttpClient Participante, HttpClient Outro, int AtividadeId);

    /// <summary>A leader, a unit with one member, and an activity assigned to that member.</summary>
    async Task<Cenario> CriarCenarioAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        var liderEmail = ApiClientExtensions.UniqueEmail("lider");
        var lider = await factory.CreateUserAsync(liderEmail, "senha-forte-123", Usuario.Roles.Lider);
        var liderClient = await factory.CreateClient().AuthenticateAsync(liderEmail);

        var participanteEmail = ApiClientExtensions.UniqueEmail("dbv");
        var participante = await factory.CreateUserAsync(participanteEmail, "senha-forte-123", Usuario.Roles.Desbravador);
        var outroEmail = ApiClientExtensions.UniqueEmail("outro");
        await factory.CreateUserAsync(outroEmail, "senha-forte-123", Usuario.Roles.Desbravador);

        // Same payload shapes the TCCDBV app sends.
        var unidade = await liderClient.PostAsJsonAsync("/api/Unidade", new
        {
            name = $"Unidade {Guid.NewGuid():N}",
            agetrack = "10",
            sex = "M",
            liderid = lider.Id,
            membros = new[] { new { id = participante.Id, name = "x" } },
        }, ct);
        Assert.Equal(HttpStatusCode.Created, unidade.StatusCode);
        var unidadeJson = await unidade.ReadJsonAsync();

        var atividade = await liderClient.PostAsJsonAsync("/api/Atividade", new
        {
            desbravadores = new[] { new { id = participante.Id } },
            unidade = new { id = unidadeJson["id"]!.GetValue<int>(), name = "ignored" },
            descricao = "Descrição longa o bastante da atividade",
            titulo = $"Atividade {Guid.NewGuid():N}",
        }, ct);
        Assert.Equal(HttpStatusCode.Created, atividade.StatusCode);

        return new Cenario(
            liderClient,
            await factory.CreateClient().AuthenticateAsync(participanteEmail),
            await factory.CreateClient().AuthenticateAsync(outroEmail),
            (await atividade.ReadJsonAsync())["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task Participant_report_returns_2xx_and_is_saved()
    {
        var c = await CriarCenarioAsync();

        // The app sends the whole activity back with nulls and a capitalised "Relatorio".
        var response = await c.Participante.PutAsJsonAsync("/api/Atividade", new Dictionary<string, object?>
        {
            ["id"] = c.AtividadeId,
            ["relatorio"] = null,
            ["finalizada"] = true,
            ["desbravadores"] = null,
            ["unidade"] = null,
            ["Relatorio"] = "Relatório enviado pelo desbravador",
        }, TestContext.Current.CancellationToken);

        Assert.True(response.IsSuccessStatusCode, $"Expected 2xx, got {(int)response.StatusCode}");
        var body = await response.ReadJsonAsync();
        Assert.Equal("Relatório enviado pelo desbravador", body["relatorio"]!.GetValue<string>());
        Assert.False(body["finalizada"]!.GetValue<bool>());

        var list = await c.Participante.GetFromJsonAsync<List<Dictionary<string, object>>>(
            "/api/Atividade/atividadesdesbravador", ApiClientExtensions.Json, TestContext.Current.CancellationToken);
        Assert.Single(list!);
    }

    [Fact]
    public async Task Leader_update_returns_2xx_and_finishes_the_activity()
    {
        var c = await CriarCenarioAsync();

        var response = await c.Lider.PutAsJsonAsync("/api/Atividade",
            new { id = c.AtividadeId, relatorio = "Revisado pelo líder" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.ReadJsonAsync())["finalizada"]!.GetValue<bool>());

        var again = await c.Participante.PutAsJsonAsync("/api/Atividade",
            new { id = c.AtividadeId, relatorio = "tarde demais" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Non_participant_cannot_update_the_activity()
    {
        var c = await CriarCenarioAsync();

        var response = await c.Outro.PutAsJsonAsync("/api/Atividade",
            new { id = c.AtividadeId, relatorio = "intruso" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_activity_returns_404()
    {
        var c = await CriarCenarioAsync();

        var response = await c.Lider.PutAsJsonAsync("/api/Atividade", new { id = 999_999 }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_Desbravador_cannot_create_activities()
    {
        var c = await CriarCenarioAsync();

        var response = await c.Participante.PostAsJsonAsync("/api/Atividade",
            new { titulo = "Nova", descricao = "Descrição" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
