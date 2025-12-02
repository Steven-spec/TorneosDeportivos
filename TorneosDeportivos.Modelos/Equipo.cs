using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Equipo
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Nombre { get; set; }

        public string? Ciudad { get; set; }

        // Navegación
        public List<Inscripcion>? Inscripciones { get; set; }
        public List<Jugador>? Jugadores { get; set; }
    }
}