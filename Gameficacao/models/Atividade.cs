using System.Collections.Generic;

namespace Desbravadores.models
{
    public class Atividade
    {
        public int Id { get; set; }
        public string Descricao { get; set; }
        public int? UnidadeId { get; set; }
        public bool Finalizada { get; set; }
        public string Relatorio { get; set; }
        public string Titulo { get; set; }

        public Unidade Unidade { get; set; }

        public virtual ICollection<Usuario> Desbravadores { get; set; }

    }
}
