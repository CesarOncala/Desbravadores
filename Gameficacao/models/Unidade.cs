namespace Desbravadores.models
{
    public class Unidade
    {
        public string? Name { get; set; }
        public int AgeTrack { get; set; }
        public int LiderId { get; set; }
        public char Sex { get; set; }
        public int Id { get; set; }

        public ICollection<Atividade> Atividades { get; set; } = new List<Atividade>();
        public ICollection<Usuario> Membros { get; set; } = new List<Usuario>();
    }
}
