using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Inscripcion
    {
        [Key]
        public int Id { get; set; }

        // FK
        public int TorneoId { get; set; }
        public int EquipoId { get; set; }

        public int? Grupo { get; set; } // Para fase de grupos (1, 2, 3, 4)

        public DateTime FechaInscripcion { get; set; } = DateTime.Now;

        // Navegación
        public Torneo? Torneo { get; set; }
        public Equipo? Equipo { get; set; }
    }
}