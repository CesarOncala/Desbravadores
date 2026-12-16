using Desbravadores.models;
using Microsoft.EntityFrameworkCore;

namespace Desbravadores.Data
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }

        public DbSet<Unidade> Unidades { get; set; }
        public DbSet<Atividade> Atividades { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }

        /// <summary>
        /// Controllers that attach a client-supplied object graph (Update) must never overwrite
        /// stored password hashes: the hash is not part of any request or response.
        /// </summary>
        public void KeepStoredPasswordHashes()
        {
            foreach (var entry in ChangeTracker.Entries<Usuario>())
            {
                if (entry.State == EntityState.Modified)
                    entry.Property(o => o.PasswordHash).IsModified = false;
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Usuario>()
                .HasOne(o => o.Unidade)
                .WithMany(o => o.Membros)
                .HasForeignKey(o => o.UnidadeId);

            modelBuilder.Entity<Usuario>()
                .HasMany(o => o.Atividades)
                .WithMany(o => o.Desbravadores);

            modelBuilder.Entity<Unidade>()
                .HasMany(o => o.Atividades)
                .WithOne(o => o.Unidade);
        
        }

    }
}
