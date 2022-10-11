using Desbravadores.Data;
using Desbravadores.models;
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
        readonly IConfiguration _configuration;

        public UsersController(DataContext context, IConfiguration configuration)
        {
            this._configuration = configuration;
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
            int userId = int.Parse(User.Claims.FirstOrDefault(o => o.Type == "UserId").Value);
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
        public async Task<IActionResult> Authenticate([FromBody] UsuarioDTO user)
        {
            var userData = this._context.Usuarios.Include(o=> o.Unidade).FirstOrDefault(o => o.Email.Trim().ToUpper() == user.Email.ToUpper().Trim()
             && user.Password == user.Password
            );

            if (userData is null)
                return NotFound(new { Message = "Email ou senha inválidos!" });

            var jwtToken = await GenerateJwtToken(userData);

            return Ok(new { user = jwtToken.user, jwt = jwtToken.token });
        }

        async Task<(Usuario user, string token)> GenerateJwtToken(Usuario user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_configuration["AppSettings:Secret"]);

            var claims = new ClaimsIdentity(new Claim[]
            {
                        new Claim(ClaimTypes.NameIdentifier, user.Name),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, user.Role.ToString()),
                        new Claim(ClaimTypes.DateOfBirth, user.YearOfBirth.ToString()),
                        new Claim("UserId", user.Id.ToString()),
                        new Claim("Nivel", user.Nivel.ToString()),
                        new Claim("Score",user.Score.ToString()),
                        new Claim("Unidade",user.Unidade?.Name.ToString() ?? "Sem unidade 😒"),
            });

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = claims,
                Expires = DateTime.UtcNow.AddHours(8),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);

            return (user, tokenHandler.WriteToken(token));

        }




    }
}
