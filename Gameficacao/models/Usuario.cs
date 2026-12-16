namespace Desbravadores.models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int? UnidadeId { get; set; }
        public int Score { get; set; }
        public string? Email { get; set; }
        public Roles Role { get; set; }
        public int YearOfBirth { get; set; }
        /// <summary>Password hash produced by <see cref="Desbravadores.Security.UsuarioPasswordHasher"/>. Never serialized.</summary>
        [Newtonsoft.Json.JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public string? PasswordHash { get; set; }
        public int Nivel { get; set; }

        public Unidade? Unidade { get; set; }

        public ICollection<Atividade> Atividades { get; set; } = new List<Atividade>();

        public enum Roles
        {
            Desbravador,
            Lider,
        }
    }
}
