using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Torneo
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Nombre { get; set; }

        [Required]
        public string Tipo { get; set; } // "Liga", "Copa", "Mixto"

        public DateTime FechaInicio { get; set; }

        public DateTime FechaFin { get; set; }

        public bool Iniciado { get; set; } = false;

        public bool Finalizado { get; set; } = false;

        public int? EquipoCampeonId { get; set; }

        // Navegación
        public List<Inscripcion>? Inscripciones { get; set; }
        public List<Partido>? Partidos { get; set; }
        public Equipo? EquipoCampeon { get; set; }
    }
}