namespace TorneosDeportivos.DTOs
{
    // DTOs para las peticiones
    public class CrearTorneoDto
    {
        public string Nombre { get; set; }
        public string Tipo { get; set; } // "Liga", "Copa", "Mixto"
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
    }

    public class InscribirEquipoDto
    {
        public int TorneoId { get; set; }
        public int EquipoId { get; set; }
    }

    public class RegistrarResultadoDto
    {
        public int PartidoId { get; set; }
        public int GolesLocal { get; set; }
        public int GolesVisitante { get; set; }
        public bool DefinidoPorPenales { get; set; } = false;
        public List<GolDto>? Goles { get; set; }
        public List<TarjetaDto>? Tarjetas { get; set; }
    }

    public class GolDto
    {
        public int JugadorId { get; set; }
        public int Minuto { get; set; }
    }

    public class TarjetaDto
    {
        public int JugadorId { get; set; }
        public string Tipo { get; set; } // "Amarilla", "Roja"
        public int Minuto { get; set; }
    }

    public class CrearEquipoDto
    {
        public string Nombre { get; set; }
        public string? Ciudad { get; set; }
    }

    public class CrearJugadorDto
    {
        public string Nombre { get; set; }
        public int Edad { get; set; }
        public string? Posicion { get; set; }
        public int EquipoId { get; set; }
    }
}