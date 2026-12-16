using Desbravadores.Data;
using Desbravadores.models;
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
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {

        readonly DataContext _context;
        readonly ITokenService _tokenService;

        public UsersController(DataContext context, ITokenService tokenService)
        {
            this._tokenService = tokenService;
            this._context = context;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> register([FromBody] Usuario usuario)
        {
            var userExist = await this._context.Usuarios.AsNoTracking()
                   .FirstOrDefaultAsync(o => o.Email.Trim().ToUpper() == usuario.Email.ToUpper().Trim());

            if (userExist is not null)
                return BadRequest(new { Message = "Email já cadastrado!" });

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
        public IActionResult Authenticate([FromBody] UsuarioDTO user)
        {
            var userData = this._context.Usuarios.Include(o=> o.Unidade).FirstOrDefault(o => o.Email.Trim().ToUpper() == user.Email.ToUpper().Trim()
             && o.password == user.Password
            );

            if (userData is null)
                return NotFound(new { Message = "Email ou senha inválidos!" });

            return Ok(new { user = userData, jwt = this._tokenService.CreateToken(userData) });
        }
    }
}
