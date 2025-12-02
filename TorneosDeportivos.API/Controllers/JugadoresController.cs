using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Data;
using TorneosDeportivos.DTOs;
using TorneosDeportivos.Modelos;

namespace TorneosDeportivos.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JugadoresController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public JugadoresController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Jugador>>> GetJugadores()
        {
            return await _context.Jugadores
                .Include(j => j.Equipo)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Jugador>> GetJugador(int id)
        {
            var jugador = await _context.Jugadores
                .Include(j => j.Equipo)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (jugador == null)
                return NotFound();

            return jugador;
        }

        [HttpPost]
        public async Task<ActionResult<Jugador>> CreateJugador(CrearJugadorDto dto)
        {
            var equipoExiste = await _context.Equipos.AnyAsync(e => e.Id == dto.EquipoId);
            if (!equipoExiste)
                return NotFound("Equipo no encontrado");

            var jugador = new Jugador
            {
                Nombre = dto.Nombre,
                Edad = dto.Edad,
                Posicion = dto.Posicion,
                EquipoId = dto.EquipoId
            };

            _context.Jugadores.Add(jugador);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetJugador), new { id = jugador.Id }, jugador);
        }

        [HttpGet("equipo/{equipoId}")]
        public async Task<ActionResult<IEnumerable<Jugador>>> GetJugadoresPorEquipo(int equipoId)
        {
            var jugadores = await _context.Jugadores
                .Where(j => j.EquipoId == equipoId)
                .Include(j => j.Equipo)
                .ToListAsync();

            return jugadores;
        }
    }
}