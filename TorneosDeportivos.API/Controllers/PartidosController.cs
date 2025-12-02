using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Data;
using TorneosDeportivos.DTOs;
using TorneosDeportivos.Modelos;

namespace TorneosDeportivos.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PartidosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PartidosController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Partido>>> GetPartidos()
        {
            return await _context.Partidos
                .Include(p => p.EquipoLocal)
                .Include(p => p.EquipoVisitante)
                .Include(p => p.Torneo)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Partido>> GetPartido(int id)
        {
            var partido = await _context.Partidos
                .Include(p => p.EquipoLocal)
                .Include(p => p.EquipoVisitante)
                .Include(p => p.Torneo)
                .Include(p => p.Goles)
                    .ThenInclude(g => g.Jugador)
                .Include(p => p.Tarjetas)
                    .ThenInclude(t => t.Jugador)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (partido == null)
                return NotFound();

            return partido;
        }

        [HttpGet("torneo/{torneoId}")]
        public async Task<ActionResult<IEnumerable<Partido>>> GetPartidosPorTorneo(int torneoId)
        {
            var partidos = await _context.Partidos
                .Where(p => p.TorneoId == torneoId)
                .Include(p => p.EquipoLocal)
                .Include(p => p.EquipoVisitante)
                .OrderBy(p => p.FechaHora)
                .ToListAsync();

            return partidos;
        }

        [HttpPost("{id}/resultado")]
        public async Task<ActionResult> RegistrarResultado(int id, RegistrarResultadoDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var partido = await _context.Partidos
                    .Include(p => p.Torneo)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (partido == null)
                    return NotFound("Partido no encontrado");

                if (partido.Jugado)
                    return BadRequest("Este partido ya tiene resultado registrado");

                // Validar que sea eliminación directa si no hay empates
                if (partido.Fase != "Grupos" && partido.Fase != "Liga" && dto.GolesLocal == dto.GolesVisitante && !dto.DefinidoPorPenales)
                    return BadRequest("En eliminación directa no puede haber empates. Debe definirse por penales.");

                // Registrar resultado
                partido.Jugado = true;
                partido.GolesLocal = dto.GolesLocal;
                partido.GolesVisitante = dto.GolesVisitante;
                partido.DefinidoPorPenales = dto.DefinidoPorPenales;

                // Determinar ganador
                if (dto.GolesLocal > dto.GolesVisitante)
                    partido.EquipoGanadorId = partido.EquipoLocalId;
                else if (dto.GolesVisitante > dto.GolesLocal)
                    partido.EquipoGanadorId = partido.EquipoVisitanteId;
                else if (dto.DefinidoPorPenales)
                {
                    // En penales debe especificarse el ganador en los goles
                    return BadRequest("Para definición por penales, debe especificar quién ganó");
                }

                // Registrar goles
                if (dto.Goles != null)
                {
                    foreach (var golDto in dto.Goles)
                    {
                        var gol = new Gol
                        {
                            PartidoId = id,
                            JugadorId = golDto.JugadorId,
                            Minuto = golDto.Minuto
                        };
                        _context.Goles.Add(gol);
                    }
                }

                // Registrar tarjetas
                if (dto.Tarjetas != null)
                {
                    foreach (var tarjetaDto in dto.Tarjetas)
                    {
                        var tarjeta = new Tarjeta
                        {
                            PartidoId = id,
                            JugadorId = tarjetaDto.JugadorId,
                            Tipo = tarjetaDto.Tipo,
                            Minuto = tarjetaDto.Minuto
                        };
                        _context.Tarjetas.Add(tarjeta);
                    }
                }

                await _context.SaveChangesAsync();

                // Verificar si es final y determinar campeón
                if (partido.Fase == "Final")
                {
                    var torneo = partido.Torneo;
                    if (torneo != null)
                    {
                        torneo.EquipoCampeonId = partido.EquipoGanadorId;
                        torneo.Finalizado = true;
                        await _context.SaveChangesAsync();
                    }
                }

                // Generar siguiente fase si es eliminación directa
                if (partido.Fase == "Cuartos")
                {
                    await GenerarSiguienteFase(partido.TorneoId, "Cuartos", "Semis");
                }
                else if (partido.Fase == "Semis")
                {
                    await GenerarSiguienteFase(partido.TorneoId, "Semis", "Final");
                }

                await transaction.CommitAsync();
                return Ok("Resultado registrado exitosamente");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest($"Error al registrar resultado: {ex.Message}");
            }
        }

        private async Task GenerarSiguienteFase(int torneoId, string faseActual, string siguienteFase)
        {
            var partidosFase = await _context.Partidos
                .Where(p => p.TorneoId == torneoId && p.Fase == faseActual && p.Jugado)
                .ToListAsync();

            // Verificar que todos los partidos de la fase estén jugados
            var totalPartidosFase = await _context.Partidos
                .CountAsync(p => p.TorneoId == torneoId && p.Fase == faseActual);

            if (partidosFase.Count < totalPartidosFase)
                return; // No todos los partidos están jugados

            var ganadores = partidosFase
                .Where(p => p.EquipoGanadorId.HasValue)
                .Select(p => p.EquipoGanadorId!.Value)
                .ToList();

            var ultimoPartido = partidosFase.Max(p => p.FechaHora);
            var fechaSiguienteFase = ultimoPartido.AddDays(7);

            for (int i = 0; i < ganadores.Count; i += 2)
            {
                if (i + 1 < ganadores.Count)
                {
                    var nuevoPartido = new Partido
                    {
                        TorneoId = torneoId,
                        EquipoLocalId = ganadores[i],
                        EquipoVisitanteId = ganadores[i + 1],
                        FechaHora = fechaSiguienteFase,
                        Fase = siguienteFase,
                        Jugado = false
                    };

                    _context.Partidos.Add(nuevoPartido);
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}