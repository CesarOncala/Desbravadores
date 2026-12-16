using Desbravadores.Contracts;
using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Controllers;

[Authorize(Roles = AppRoles.Todos)]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AtividadeController(DataContext context) : ApiControllerBase
{
    [Authorize(Roles = AppRoles.Lider)]
    [HttpPost]
    [ProducesResponseType<AtividadeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post([FromBody] AtividadeCreateRequest request, CancellationToken ct)
    {
        var titulo = request.Titulo!.Trim();
        if (await TituloEmUsoAsync(titulo, exceptId: 0, ct))
            return Error(StatusCodes.Status400BadRequest, "Já existe uma atividade com este titulo!");

        var unidadeId = request.UnidadeId ?? request.Unidade?.Id;
        Unidade? unidade = null;
        if (unidadeId is not null)
        {
            unidade = await context.Unidades.FindAsync([unidadeId.Value], ct);
            if (unidade is null)
                return Error(StatusCodes.Status400BadRequest, "Unidade não encontrada!");
        }

        var ids = (request.Desbravadores ?? []).Select(o => o.Id).Distinct().ToList();
        var desbravadores = await context.Usuarios.Where(o => ids.Contains(o.Id)).ToListAsync(ct);
        if (desbravadores.Count != ids.Count)
            return Error(StatusCodes.Status400BadRequest, "Um ou mais desbravadores não existem!");

        var atividade = new Atividade
        {
            Titulo = titulo,
            Descricao = request.Descricao,
            Unidade = unidade,
            Desbravadores = desbravadores,
        };

        context.Atividades.Add(atividade);
        await context.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, atividade.ToResponse());
    }

    /// <summary>
    /// A Desbravador who takes part in the activity sends the report (<c>relatorio</c>).
    /// The Lider of the activity's unit reviews it: the update marks the activity as finished.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<AtividadeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Put([FromBody] AtividadeUpdateRequest request, CancellationToken ct)
    {
        var atividade = await context.Atividades
            .Include(o => o.Unidade)
            .Include(o => o.Desbravadores)
            .FirstOrDefaultAsync(o => o.Id == request.Id, ct);

        if (atividade is null)
            return Error(StatusCodes.Status404NotFound, "Não encontrado!");

        var userId = User.GetUserId();

        if (User.IsLider())
        {
            if (atividade.Unidade is not null && atividade.Unidade.LiderId != userId)
                return Error(StatusCodes.Status403Forbidden, "Apenas o líder da unidade pode finalizar esta atividade.");

            if (request.Titulo is not null)
            {
                var titulo = request.Titulo.Trim();
                if (await TituloEmUsoAsync(titulo, atividade.Id, ct))
                    return Error(StatusCodes.Status400BadRequest, "Já existe uma atividade com este titulo!");
                atividade.Titulo = titulo;
            }

            if (request.Descricao is not null) atividade.Descricao = request.Descricao;
            if (request.Relatorio is not null) atividade.Relatorio = request.Relatorio;
            atividade.Finalizada = true;
        }
        else
        {
            if (atividade.Desbravadores.All(o => o.Id != userId))
                return Error(StatusCodes.Status403Forbidden, "Você não participa desta atividade.");

            if (atividade.Finalizada)
                return Error(StatusCodes.Status409Conflict, "Esta atividade já foi finalizada.");

            atividade.Relatorio = request.Relatorio;
        }

        await context.SaveChangesAsync(ct);
        return Ok(atividade.ToResponse());
    }

    [Authorize(Roles = AppRoles.Lider)]
    [HttpGet("atividadeslider")]
    public async Task<IEnumerable<AtividadeResponse>> GetAtividadesLider(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return (await Atividades().Where(o => o.Unidade!.LiderId == userId).ToListAsync(ct)).Select(o => o.ToResponse());
    }

    [Authorize(Roles = AppRoles.Desbravador)]
    [HttpGet("atividadesdesbravador")]
    public async Task<IEnumerable<AtividadeResponse>> GetAtividadesDesbravador(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return (await Atividades().Where(o => o.Desbravadores.Any(d => d.Id == userId)).ToListAsync(ct))
            .Select(o => o.ToResponse());
    }

    IQueryable<Atividade> Atividades() => context.Atividades.AsNoTracking()
        .Include(o => o.Unidade)
        .Include(o => o.Desbravadores)
        .OrderBy(o => o.Id);

    Task<bool> TituloEmUsoAsync(string titulo, int exceptId, CancellationToken ct)
    {
        var normalized = titulo.ToUpperInvariant();
        return context.Atividades.AnyAsync(o => o.Id != exceptId && o.Titulo!.Trim().ToUpper() == normalized, ct);
    }
}
