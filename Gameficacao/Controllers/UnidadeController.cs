using Desbravadores.Contracts;
using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Controllers;

[Authorize(Roles = AppRoles.Lider)]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class UnidadeController(DataContext context) : ApiControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<UnidadeResponse>> GetAll(CancellationToken ct) =>
        (await context.Unidades.AsNoTracking().Include(o => o.Membros).OrderBy(o => o.Name).ToListAsync(ct))
            .Select(o => o.ToResponse());

    [HttpGet("UnidadesList")]
    public async Task<IEnumerable<SelectItem<UnidadeResumo>>> UnidadesList(CancellationToken ct) =>
        (await context.Unidades.AsNoTracking().OrderBy(o => o.Name).ToListAsync(ct))
            .Select(o => new SelectItem<UnidadeResumo>(o.Name, o.Id, o.ToResumo()));

    [HttpPost]
    [ProducesResponseType<UnidadeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Post([FromBody] UnidadeRequest request, CancellationToken ct)
    {
        var unidade = new Unidade();
        var error = await ApplyAsync(unidade, request, ct);
        if (error is not null)
            return error;

        context.Unidades.Add(unidade);
        await context.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, unidade.ToResponse());
    }

    [HttpPut]
    [ProducesResponseType<UnidadeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put([FromBody] UnidadeRequest request, CancellationToken ct)
    {
        var unidade = await context.Unidades.Include(o => o.Membros).FirstOrDefaultAsync(o => o.Id == request.Id, ct);
        if (unidade is null)
            return Error(StatusCodes.Status404NotFound, "Unidade não encontrada!");

        var error = await ApplyAsync(unidade, request, ct);
        if (error is not null)
            return error;

        await context.SaveChangesAsync(ct);
        return Ok(unidade.ToResponse());
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType<IEnumerable<UnidadeResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var unidade = await context.Unidades
            .Include(o => o.Membros)
            .Include(o => o.Atividades)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
        if (unidade is null)
            return Error(StatusCodes.Status404NotFound, "Unidade não encontrada!");

        // Members are unlinked (not deleted); the unit's activities are deleted with it,
        // as the database cascade already did before.
        foreach (var membro in unidade.Membros)
            membro.UnidadeId = null;
        context.Atividades.RemoveRange(unidade.Atividades);

        context.Unidades.Remove(unidade);
        await context.SaveChangesAsync(ct);
        return Ok(await GetAll(ct));
    }

    /// <summary>Validates the request and copies it onto <paramref name="unidade"/>.</summary>
    async Task<IActionResult?> ApplyAsync(Unidade unidade, UnidadeRequest request, CancellationToken ct)
    {
        var name = request.Name!.Trim();
        var normalized = name.ToUpperInvariant();
        if (await context.Unidades.AnyAsync(o => o.Id != unidade.Id && o.Name!.Trim().ToUpper() == normalized, ct))
            return Error(StatusCodes.Status400BadRequest, "Já existe uma unidade com este nome!");

        if (!await context.Usuarios.AnyAsync(o => o.Id == request.LiderId && o.Role == Usuario.Roles.Lider, ct))
            return Error(StatusCodes.Status400BadRequest, "O líder informado não existe ou não é um Líder.");

        var ids = (request.Membros ?? []).Select(o => o.Id).Distinct().ToList();
        var membros = await context.Usuarios.Where(o => ids.Contains(o.Id)).ToListAsync(ct);
        if (membros.Count != ids.Count)
            return Error(StatusCodes.Status400BadRequest, "Um ou mais membros não existem!");

        if (membros.Any(o => o.UnidadeId is not null && o.UnidadeId != unidade.Id))
            return Error(StatusCodes.Status400BadRequest, "Um ou mais membros já estão em outra unidade!");

        unidade.Name = name;
        unidade.AgeTrack = request.AgeTrack;
        unidade.Sex = request.Sex;
        unidade.LiderId = request.LiderId;

        foreach (var removido in unidade.Membros.Where(o => !ids.Contains(o.Id)).ToList())
        {
            removido.UnidadeId = null;
            unidade.Membros.Remove(removido);
        }

        foreach (var membro in membros.Where(m => !unidade.Membros.Contains(m)))
            unidade.Membros.Add(membro);

        return null;
    }
}
