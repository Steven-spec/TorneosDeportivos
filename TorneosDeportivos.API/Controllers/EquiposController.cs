using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Data;
using TorneosDeportivos.DTOs;
using TorneosDeportivos.Modelos;

namespace TorneosDeportivos.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EquiposController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public EquiposController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Equipo>>> GetEquipos()
        {
            return await _context.Equipos
                .Include(e => e.Jugadores)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Equipo>> GetEquipo(int id)
        {
            var equipo = await _context.Equipos
                .Include(e => e.Jugadores)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipo == null)
                return NotFound();

            return equipo;
        }

        [HttpPost]
        public async Task<ActionResult<Equipo>> CreateEquipo(CrearEquipoDto dto)
        {
            var equipo = new Equipo
            {
                Nombre = dto.Nombre,
                Ciudad = dto.Ciudad
            };

            _context.Equipos.Add(equipo);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetEquipo), new { id = equipo.Id }, equipo);
        }

        [HttpGet("historial/{equipo1Id}/{equipo2Id}")]
        public async Task<ActionResult> GetHistorial(int equipo1Id, int equipo2Id)
        {
            var partidos = await _context.Partidos
                .Where(p => (p.EquipoLocalId == equipo1Id && p.EquipoVisitanteId == equipo2Id) ||
                           (p.EquipoLocalId == equipo2Id && p.EquipoVisitanteId == equipo1Id))
                .Where(p => p.Jugado)
                .Include(p => p.EquipoLocal)
                .Include(p => p.EquipoVisitante)
                .Include(p => p.Torneo)
                .OrderByDescending(p => p.FechaHora)
                .Select(p => new
                {
                    p.Id,
                    Torneo = p.Torneo!.Nombre,
                    p.FechaHora,
                    EquipoLocal = p.EquipoLocal!.Nombre,
                    EquipoVisitante = p.EquipoVisitante!.Nombre,
                    p.GolesLocal,
                    p.GolesVisitante,
                    Ganador = p.EquipoGanadorId == equipo1Id ? p.EquipoLocal!.Nombre :
                             p.EquipoGanadorId == equipo2Id ? p.EquipoVisitante!.Nombre : "Empate"
                })
                .ToListAsync();

            return Ok(partidos);
        }
    }
}