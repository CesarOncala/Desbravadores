using Desbravadores.Data;
using Desbravadores.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Desbravadores.Controllers
{
    [Authorize(Roles = "Lider")]
    [Route("api/[controller]")]
    [ApiController]
    public class UnidadeController : ControllerBase
    {
        readonly DataContext _context;

        public UnidadeController(DataContext context)
        {
            this._context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await this._context.Unidades.Include(o => o.Membros).ToListAsync());
        }


        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var obj = await this._context.Unidades.FindAsync(id);

            if (obj == null)
                return NotFound(new { sucess = false, Message = "Unidade não encontrada!" });

            this._context.Unidades.Remove(obj);
            await this._context.SaveChangesAsync();
            return Ok(await this._context.Unidades.ToListAsync());
        }



        [HttpPut]
        public async Task<IActionResult> Put([FromBody] Unidade unidade)
        {
            var unidadeData = await this._context.Unidades.AsNoTracking()
                  .FirstOrDefaultAsync(o => o.Id == unidade.Id);

            if (unidadeData == null)
                return NotFound(new { sucess = false, Message = "Unidade não encontrada!" });

            if (VerificaMembrosExisteOutraUnidade(unidade))
                return BadRequest(new { sucess = false, Message = "Um ou mais membros já estão em outra unidade!" });


            var ids = unidade.Membros.Select(o => o.Id).ToList();
            var removerMembros = await this._context.Usuarios.Where(o => !ids.Any(x => x == o.Id) && unidade.Id == o.UnidadeId).ToListAsync();
            removerMembros.ForEach(o => o.UnidadeId = null);
            this._context.UpdateRange(removerMembros);
            await this._context.SaveChangesAsync();


            this._context.Update(unidade);
            this._context.KeepStoredPasswordHashes();
            await this._context.SaveChangesAsync();

            return Ok(unidade);
        }


        [HttpGet("UnidadesList")]
        public async Task<IActionResult> UnidadesList()
        {
          return Ok((await this._context.Unidades.ToListAsync())
               .Select(o => new { 
                      item = o.Name,
                      id = o.Id,
                      obj = o
               }));
        }



        [HttpPost]
        public async Task<IActionResult> Post([FromBody] Unidade unidade)
        {

            if ((await this._context.Unidades.
                 FirstOrDefaultAsync(o => o.Name.ToUpper().Trim() == unidade.Name.ToUpper().Trim())) is null)
            {

                if (VerificaMembrosExisteOutraUnidade(unidade))
                    return BadRequest(new { sucess = false, Message = "Um ou mais membros já estão em outra unidade!" });

                this._context.Update(unidade);
            this._context.KeepStoredPasswordHashes();
                await this._context.SaveChangesAsync();

                return Ok(unidade);

            }

            return BadRequest(new { sucess = false, Message = "Já existe uma unidade com este nomes!" });

        }

        bool VerificaMembrosExisteOutraUnidade(Unidade unidade)
        {
            var ids = unidade.Membros.Select(o => o.Id).ToList();
            var membrosEmOutraUnidade = this._context.Usuarios.Where(o => ids.Any(x => x == o.Id) && unidade.Id != o.UnidadeId && o.UnidadeId != null);

            return membrosEmOutraUnidade.Any();
        }



    }
}
