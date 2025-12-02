using System.ComponentModel.DataAnnotations;

namespace TorneosDeportivos.Modelos
{
    public class Gol
    {
        [Key]
        public int Id { get; set; }

        // FK
        public int PartidoId { get; set; }
        public int JugadorId { get; set; }

        public int Minuto { get; set; }

        // Navegación
        public Partido? Partido { get; set; }
        public Jugador? Jugador { get; set; }
    }
}