using System.Collections.Generic;

namespace Desbravadores.models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int? UnidadeId { get; set; }
        public int Score { get; set; }
        public string Email { get; set; }
        public Roles Role { get; set; }
        public int YearOfBirth { get; set; }
        public string password { get; set; }
        public int Nivel { get; set; }

        public Unidade Unidade { get; set; }

        public ICollection<Atividade> Atividades { get; set; }

        public enum Roles
        {
            Desbravador,
            Lider,
        }
    }
}
