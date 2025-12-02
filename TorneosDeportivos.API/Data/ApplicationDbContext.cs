using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;
using TorneosDeportivos.Modelos;

namespace TorneosDeportivos.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Torneo> Torneos { get; set; }
        public DbSet<Equipo> Equipos { get; set; }
        public DbSet<Jugador> Jugadores { get; set; }
        public DbSet<Inscripcion> Inscripciones { get; set; }
        public DbSet<Partido> Partidos { get; set; }
        public DbSet<Gol> Goles { get; set; }
        public DbSet<Tarjeta> Tarjetas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configurar relaciones de Partido
            modelBuilder.Entity<Partido>()
                .HasOne(p => p.EquipoLocal)
                .WithMany()
                .HasForeignKey(p => p.EquipoLocalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Partido>()
                .HasOne(p => p.EquipoVisitante)
                .WithMany()
                .HasForeignKey(p => p.EquipoVisitanteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Partido>()
                .HasOne(p => p.EquipoGanador)
                .WithMany()
                .HasForeignKey(p => p.EquipoGanadorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configurar relación de Torneo con Campeón
            modelBuilder.Entity<Torneo>()
                .HasOne(t => t.EquipoCampeon)
                .WithMany()
                .HasForeignKey(t => t.EquipoCampeonId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}