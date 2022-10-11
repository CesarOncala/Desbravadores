using Desbravadores.Data;
using Desbravadores.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Desbravadores.Controllers
{
    [Authorize(Roles = "Lider,Desbravador")]
    [Route("api/[controller]")]
    [ApiController]
    public class AtividadeController : ControllerBase
    {
        readonly DataContext _context;

        public AtividadeController(DataContext context)
        {
            this._context = context;
        }

        [Authorize(Roles = "Lider")]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] Atividade atividade)
        {
            if ((await this._context.Atividades.
                FirstOrDefaultAsync(o => o.Titulo.ToUpper().Trim() == atividade.Titulo.ToUpper().Trim())) is null)
            {

                this._context.Atividades.Update(atividade);
                await this._context.SaveChangesAsync();

                return Ok(atividade);
            }

            return BadRequest(new { sucess = false, Message = "Já existe uma atividade com este titulo!" });
        }


        [HttpPut]
        public async Task<IActionResult> Put([FromBody] Atividade atividade)
        {
            bool isLider = (User.Claims.
                FirstOrDefault(o => o.Type == ClaimTypes.Role).Value) == Usuario.Roles.Lider.ToString();

            if ((await this._context.Atividades.AsNoTracking().FirstOrDefaultAsync(o=> o.Id == atividade.Id)) is not null)
            {
                atividade.Finalizada = isLider;

                this._context.Update(atividade);
                await this._context.SaveChangesAsync();
            }

            return NotFound(new { sucess = false, Message = "Não encontrado!" });

        }


        [Authorize(Roles = "Lider")]
        [HttpGet("atividadeslider")]
        public async Task<IActionResult> GetAtividadesLider()
        {
            int userId = int.Parse(User.Claims.FirstOrDefault(o => o.Type == "UserId").Value);

            var q = await this._context.Unidades.Include(o => o.Atividades)
                    .Where(o => o.LiderId == userId).ToListAsync();

            return Ok(q.SelectMany(o => o.Atividades));

        }

        [Authorize(Roles = "Desbravador")]
        [HttpGet("atividadesdesbravador")]
        public async Task<IActionResult> GetAtividadesDesbravador()
        {
            int userId = int.Parse(User.Claims.FirstOrDefault(o => o.Type == "UserId").Value);

            var q = await this._context.Usuarios.Include(o=> o.Atividades).ThenInclude(o=> o.Unidade)
                .Where(o=> o.Id == userId).ToListAsync();

            return Ok(q.SelectMany(o => o.Atividades));

        }


    }
}
