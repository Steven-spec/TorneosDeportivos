using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Jugador
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Nombre { get; set; }

        public int Edad { get; set; }

        public string? Posicion { get; set; }

        // FK
        public int EquipoId { get; set; }

        // Navegación
        public Equipo? Equipo { get; set; }
        public List<Gol>? Goles { get; set; }
        public List<Tarjeta>? Tarjetas { get; set; }
    }
}