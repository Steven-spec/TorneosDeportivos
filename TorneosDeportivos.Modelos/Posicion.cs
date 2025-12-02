namespace TorneosDeportivos.Modelos
{
    // Clase para calcular tabla de posiciones (no va a la BD)
    public class Posicion
    {
        public int EquipoId { get; set; }
        public string NombreEquipo { get; set; }
        public int PartidosJugados { get; set; }
        public int Ganados { get; set; }
        public int Empatados { get; set; }
        public int Perdidos { get; set; }
        public int GolesFavor { get; set; }
        public int GolesContra { get; set; }
        public int DiferenciaGoles { get; set; }
        public int Puntos { get; set; }
        public int? Grupo { get; set; }
    }
}