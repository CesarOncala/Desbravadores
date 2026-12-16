using Desbravadores.Contracts;
using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Controllers;

[Authorize]
[ApiController]
[Route("api/Usuario")]
[Route("api/Users")] // Legacy route still used by the TCCDBV mobile app.
[Produces("application/json")]
public sealed class UsuarioController(
    DataContext context,
    ITokenService tokenService,
    IUsuarioPasswordHasher passwordHasher) : ApiControllerBase
{
    /// <summary>
    /// Creates an account. Self-registration always creates a Desbravador; the <c>role</c> field
    /// is honoured only when the request is authenticated as a Lider.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email!.Trim();
        if (await FindByEmail(email).AnyAsync(ct))
            return Error(StatusCodes.Status409Conflict, "Email já cadastrado!");

        var usuario = new Usuario
        {
            Name = request.Name!.Trim(),
            Email = email,
            YearOfBirth = request.YearOfBirth,
            Role = RoleRules.RoleForNewUser(User, request.Role),
        };
        usuario.PasswordHash = passwordHasher.Hash(usuario, request.Password!);

        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync(ct);

        return StatusCode(StatusCodes.Status201Created, usuario.ToResponse());
    }

    [AllowAnonymous]
    [HttpPost("authenticate")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Authenticate([FromBody] LoginRequest login, CancellationToken ct)
    {
        var usuario = await FindByEmail(login.Email!.Trim()).Include(o => o.Unidade).FirstOrDefaultAsync(ct);

        var check = usuario is null ? PasswordCheck.Failed : passwordHasher.Verify(usuario, login.Password!);
        if (usuario is null || check == PasswordCheck.Failed)
            return Error(StatusCodes.Status401Unauthorized, "Email ou senha inválidos!");

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            // Upgrades legacy plaintext (or outdated) hashes transparently.
            usuario.PasswordHash = passwordHasher.Hash(usuario, login.Password!);
            await context.SaveChangesAsync(ct);
        }

        return Ok(new LoginResponse(usuario.ToResponse(), tokenService.CreateToken(usuario)));
    }

    [Authorize(Roles = AppRoles.Lider)]
    [HttpGet("Lideres")]
    public async Task<IEnumerable<SelectItem<UsuarioResponse>>> Lideres(CancellationToken ct) =>
        (await Usuarios().Where(o => o.Role == Usuario.Roles.Lider).ToListAsync(ct)).Select(o => o.ToSelectItem());

    [Authorize(Roles = AppRoles.Lider)]
    [HttpGet("Desbravadores")]
    public async Task<IEnumerable<SelectItem<UsuarioResponse>>> Desbravadores(CancellationToken ct) =>
        (await Usuarios().Where(o => o.Role == Usuario.Roles.Desbravador).ToListAsync(ct)).Select(o => o.ToSelectItem());

    [Authorize(Roles = AppRoles.Lider)]
    [HttpGet("Desbravadores/{unidadeId:int}")]
    public async Task<IEnumerable<SelectItem<UsuarioResponse>>> Desbravadores(int unidadeId, CancellationToken ct) =>
        (await Usuarios().Where(o => o.Role == Usuario.Roles.Desbravador && o.UnidadeId == unidadeId).ToListAsync(ct))
            .Select(o => o.ToSelectItem());

    /// <summary>All users except the caller (the app's "Desbravadores" tab).</summary>
    [Authorize(Roles = AppRoles.Lider)]
    [HttpGet("ListDBVS")]
    public async Task<IEnumerable<UsuarioResponse>> ListDBVS(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return (await Usuarios().Where(o => o.Id != userId).ToListAsync(ct)).Select(o => o.ToResponse());
    }

    /// <summary>
    /// Updates a user's name, year of birth, score and level. Score and level are assigned
    /// manually by a Lider. Email, role and password cannot be changed here.
    /// </summary>
    [Authorize(Roles = AppRoles.Lider)]
    [HttpPut]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Put([FromBody] UpdateUsuarioRequest request, CancellationToken ct)
    {
        var usuario = await context.Usuarios.Include(o => o.Unidade).FirstOrDefaultAsync(o => o.Id == request.Id, ct);
        if (usuario is null)
            return Error(StatusCodes.Status404NotFound, "Usuário não encontrado!");

        if (request.Name is not null) usuario.Name = request.Name.Trim();
        if (request.YearOfBirth is { } year) usuario.YearOfBirth = year;
        if (request.Score is { } score) usuario.Score = score;
        if (request.Nivel is { } nivel) usuario.Nivel = nivel;

        await context.SaveChangesAsync(ct);
        return Ok(usuario.ToResponse());
    }

    /// <summary>Promotes a user to Lider or demotes back to Desbravador. Lider only, never on yourself.</summary>
    [Authorize(Roles = AppRoles.Lider)]
    [HttpPut("{id:int}/role")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] ChangeRoleRequest request, CancellationToken ct)
    {
        if (!RoleRules.CanChangeRole(User, id))
            return Error(StatusCodes.Status400BadRequest, "Você não pode alterar o seu próprio perfil.");

        var usuario = await context.Usuarios.Include(o => o.Unidade).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (usuario is null)
            return Error(StatusCodes.Status404NotFound, "Usuário não encontrado!");

        usuario.Role = request.Role!.Value;
        await context.SaveChangesAsync(ct);
        return Ok(usuario.ToResponse());
    }

    IQueryable<Usuario> Usuarios() => context.Usuarios.AsNoTracking().Include(o => o.Unidade).OrderBy(o => o.Name);

    IQueryable<Usuario> FindByEmail(string email)
    {
        var normalized = email.ToUpperInvariant();
        return context.Usuarios.Where(o => o.Email!.Trim().ToUpper() == normalized);
    }
}
