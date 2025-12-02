using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Partido
    {
        [Key]
        public int Id { get; set; }

        // FK
        public int TorneoId { get; set; }
        public int EquipoLocalId { get; set; }
        public int EquipoVisitanteId { get; set; }

        public DateTime FechaHora { get; set; }

        public string Fase { get; set; } // "Grupos", "Cuartos", "Semis", "Final"

        public int? Grupo { get; set; } // Para fase de grupos

        public int? Jornada { get; set; }

        public bool Jugado { get; set; } = false;

        public int? GolesLocal { get; set; }

        public int? GolesVisitante { get; set; }

        public int? EquipoGanadorId { get; set; }

        public bool? DefinidoPorPenales { get; set; }

        // Navegación
        public Torneo? Torneo { get; set; }
        public Equipo? EquipoLocal { get; set; }
        public Equipo? EquipoVisitante { get; set; }
        public Equipo? EquipoGanador { get; set; }
        public List<Gol>? Goles { get; set; }
        public List<Tarjeta>? Tarjetas { get; set; }
    }
}