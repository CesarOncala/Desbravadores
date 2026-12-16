using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Contracts;
using Desbravadores.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Desbravadores.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/Usuario")]
    [Route("api/Users")] // Legacy route still used by the TCCDBV mobile app.
    public class UsuarioController : ControllerBase
    {

        readonly DataContext _context;
        readonly ITokenService _tokenService;
        readonly IUsuarioPasswordHasher _passwordHasher;

        public UsuarioController(DataContext context, ITokenService tokenService, IUsuarioPasswordHasher passwordHasher)
        {
            this._tokenService = tokenService;
            this._passwordHasher = passwordHasher;
            this._context = context;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> register([FromBody] RegisterRequest request)
        {
            var email = request.Email!.Trim();
            var userExist = await this._context.Usuarios.AsNoTracking()
                   .AnyAsync(o => o.Email!.Trim().ToUpper() == email.ToUpper());

            if (userExist)
                return BadRequest(new { Message = "Email já cadastrado!" });

            var usuario = new Usuario
            {
                Name = request.Name!.Trim(),
                Email = email,
                YearOfBirth = request.YearOfBirth,
                Role = request.Role ?? Usuario.Roles.Desbravador,
            };
            usuario.PasswordHash = this._passwordHasher.Hash(usuario, request.Password!);

            await this._context.Usuarios.AddAsync(usuario);
            await this._context.SaveChangesAsync();

            return Ok(usuario);
        }

        [HttpGet("Lideres")]
        public async Task<IActionResult> Lideres()
        {
           return Ok((await this._context.Usuarios.Where(o=> o.Role == Usuario.Roles.Lider).ToListAsync())
               .Select(o=> new {
                    item = o.Name,
                    id = o.Id,
                    obj = o
               }));
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] Usuario user)
        {
            var UserData = await this._context.Usuarios.AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == user.Id);

            if (UserData == null)
                return NotFound(new { sucess = false, Message = "Usuário não encontrado!" });

            this._context.Update(user);
            this._context.KeepStoredPasswordHashes();
            await this._context.SaveChangesAsync();

            return Ok(user);
        }


        [HttpGet("ListDBVS")]
        public async Task<IActionResult> ListDBVS()
        {
            int userId = User.GetUserId();
            return Ok((await this._context.Usuarios.Where(o=> o.Id != userId).ToListAsync()));
        }

        [HttpGet("Desbravadores")]
        public async Task<IActionResult> Desbravadores()
        {
            return Ok((await this._context.Usuarios.Where(o => o.Role == Usuario.Roles.Desbravador).ToListAsync())
               .Select(o => new {
                   item = o.Name,
                   id = o.Id,
                   obj = o
               }));
        }

        [HttpGet("Desbravadores/{unidadeId}")]
        public async Task<IActionResult> Desbravadores(int unidadeId)
        {

            return Ok((await this._context.Usuarios.Where(o => o.Role == Usuario.Roles.Desbravador &&
            o.UnidadeId == unidadeId).ToListAsync()).Select(o=> new { 
                item = o.Name,
                id = o.Id,
                obj = o
            }));
                    
        }


        [AllowAnonymous]
        [HttpPost("authenticate")]
        public async Task<IActionResult> Authenticate([FromBody] LoginRequest login)
        {
            var email = login.Email!.Trim().ToUpper();
            var userData = await this._context.Usuarios.Include(o => o.Unidade)
                .FirstOrDefaultAsync(o => o.Email!.Trim().ToUpper() == email);

            var check = userData is null ? PasswordCheck.Failed : this._passwordHasher.Verify(userData, login.Password!);

            if (userData is null || check == PasswordCheck.Failed)
                return Unauthorized(new { Message = "Email ou senha inválidos!" });

            if (check == PasswordCheck.SuccessRehashNeeded)
            {
                // Upgrade legacy plaintext (or outdated) hashes transparently.
                userData.PasswordHash = this._passwordHasher.Hash(userData, login.Password!);
                await this._context.SaveChangesAsync();
            }

            return Ok(new { user = userData, jwt = this._tokenService.CreateToken(userData) });
        }
    }
}
