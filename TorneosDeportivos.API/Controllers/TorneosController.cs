using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Data;
using TorneosDeportivos.DTOs;
using TorneosDeportivos.Modelos;

namespace TorneosDeportivos.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TorneosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TorneosController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Torneo>>> GetTorneos()
        {
            return await _context.Torneos
                .Include(t => t.EquipoCampeon)
                .Include(t => t.Inscripciones)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Torneo>> GetTorneo(int id)
        {
            var torneo = await _context.Torneos
                .Include(t => t.EquipoCampeon)
                .Include(t => t.Inscripciones)
                    .ThenInclude(i => i.Equipo)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (torneo == null)
                return NotFound();

            return torneo;
        }

        [HttpPost]
        public async Task<ActionResult<Torneo>> CreateTorneo(CrearTorneoDto dto)
        {
            var torneo = new Torneo
            {
                Nombre = dto.Nombre,
                Tipo = dto.Tipo,
                FechaInicio = dto.FechaInicio,
                FechaFin = dto.FechaFin,
                Iniciado = false,
                Finalizado = false
            };

            _context.Torneos.Add(torneo);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTorneo), new { id = torneo.Id }, torneo);
        }

        [HttpPost("{id}/inscribir")]
        public async Task<ActionResult> InscribirEquipo(int id, InscribirEquipoDto dto)
        {
            var torneo = await _context.Torneos
                .Include(t => t.Inscripciones)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (torneo == null)
                return NotFound("Torneo no encontrado");

            if (torneo.Iniciado)
                return BadRequest("No se pueden inscribir equipos una vez iniciado el torneo");

            var equipoExiste = await _context.Equipos.AnyAsync(e => e.Id == dto.EquipoId);
            if (!equipoExiste)
                return NotFound("Equipo no encontrado");

            var yaInscrito = await _context.Inscripciones
                .AnyAsync(i => i.TorneoId == id && i.EquipoId == dto.EquipoId);

            if (yaInscrito)
                return BadRequest("El equipo ya está inscrito en este torneo");

            var cantidadInscritos = await _context.Inscripciones.CountAsync(i => i.TorneoId == id);
            if (cantidadInscritos >= 32)
                return BadRequest("El torneo ya tiene el máximo de equipos (32)");

            var inscripcion = new Inscripcion
            {
                TorneoId = id,
                EquipoId = dto.EquipoId,
                FechaInscripcion = DateTime.Now
            };

            _context.Inscripciones.Add(inscripcion);
            await _context.SaveChangesAsync();

            return Ok("Equipo inscrito exitosamente");
        }

        [HttpPost("{id}/iniciar")]
        public async Task<ActionResult> IniciarTorneo(int id)
        {
            var torneo = await _context.Torneos
                .Include(t => t.Inscripciones)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (torneo == null)
                return NotFound("Torneo no encontrado");

            if (torneo.Iniciado)
                return BadRequest("El torneo ya ha sido iniciado");

            var cantidadEquipos = torneo.Inscripciones?.Count ?? 0;
            if (cantidadEquipos < 8)
                return BadRequest("Se necesitan al menos 8 equipos para iniciar el torneo");

            // Generar calendario según el tipo
            try
            {
                await GenerarCalendario(torneo);
                torneo.Iniciado = true;
                await _context.SaveChangesAsync();
                return Ok("Torneo iniciado y calendario generado");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al generar calendario: {ex.Message}");
            }
        }

        private async Task GenerarCalendario(Torneo torneo)
        {
            var inscripciones = await _context.Inscripciones
                .Where(i => i.TorneoId == torneo.Id)
                .ToListAsync();

            var equipos = inscripciones.Select(i => i.EquipoId).ToList();

            if (torneo.Tipo == "Copa")
            {
                // Eliminación directa desde el inicio
                GenerarEliminacionDirecta(torneo.Id, equipos, "Octavos", torneo.FechaInicio);
            }
            else if (torneo.Tipo == "Liga")
            {
                // Todos contra todos (ida y vuelta)
                GenerarLiga(torneo.Id, equipos, torneo.FechaInicio);
            }
            else if (torneo.Tipo == "Mixto")
            {
                // Fase de grupos (4 grupos)
                AsignarGrupos(inscripciones);
                await _context.SaveChangesAsync();
                GenerarFaseGrupos(torneo.Id, inscripciones, torneo.FechaInicio);
            }
        }

        private void AsignarGrupos(List<Inscripcion> inscripciones)
        {
            var random = new Random();
            var equiposAleatorios = inscripciones.OrderBy(x => random.Next()).ToList();

            for (int i = 0; i < equiposAleatorios.Count; i++)
            {
                equiposAleatorios[i].Grupo = (i % 4) + 1; // Grupos 1, 2, 3, 4
            }
        }

        private void GenerarFaseGrupos(int torneoId, List<Inscripcion> inscripciones, DateTime fechaInicio)
        {
            var fecha = fechaInicio;

            for (int grupo = 1; grupo <= 4; grupo++)
            {
                var equiposGrupo = inscripciones
                    .Where(i => i.Grupo == grupo)
                    .Select(i => i.EquipoId)
                    .ToList();

                GenerarPartidosGrupo(torneoId, equiposGrupo, grupo, ref fecha);
            }
        }

        private void GenerarPartidosGrupo(int torneoId, List<int> equipos, int grupo, ref DateTime fecha)
        {
            int jornada = 1;

            for (int i = 0; i < equipos.Count; i++)
            {
                for (int j = i + 1; j < equipos.Count; j++)
                {
                    var partido = new Partido
                    {
                        TorneoId = torneoId,
                        EquipoLocalId = equipos[i],
                        EquipoVisitanteId = equipos[j],
                        FechaHora = fecha,
                        Fase = "Grupos",
                        Grupo = grupo,
                        Jornada = jornada,
                        Jugado = false
                    };

                    _context.Partidos.Add(partido);
                    fecha = fecha.AddDays(3);
                    jornada++;
                }
            }
        }

        private void GenerarLiga(int torneoId, List<int> equipos, DateTime fechaInicio)
        {
            var fecha = fechaInicio;
            int jornada = 1;

            // Ida
            for (int i = 0; i < equipos.Count; i++)
            {
                for (int j = i + 1; j < equipos.Count; j++)
                {
                    var partido = new Partido
                    {
                        TorneoId = torneoId,
                        EquipoLocalId = equipos[i],
                        EquipoVisitanteId = equipos[j],
                        FechaHora = fecha,
                        Fase = "Liga",
                        Jornada = jornada,
                        Jugado = false
                    };

                    _context.Partidos.Add(partido);
                    fecha = fecha.AddDays(3);
                }
                jornada++;
            }

            // Vuelta
            for (int i = 0; i < equipos.Count; i++)
            {
                for (int j = i + 1; j < equipos.Count; j++)
                {
                    var partido = new Partido
                    {
                        TorneoId = torneoId,
                        EquipoLocalId = equipos[j],
                        EquipoVisitanteId = equipos[i],
                        FechaHora = fecha,
                        Fase = "Liga",
                        Jornada = jornada,
                        Jugado = false
                    };

                    _context.Partidos.Add(partido);
                    fecha = fecha.AddDays(3);
                }
                jornada++;
            }
        }

        private void GenerarEliminacionDirecta(int torneoId, List<int> equipos, string fase, DateTime fechaInicio)
        {
            var fecha = fechaInicio;

            for (int i = 0; i < equipos.Count; i += 2)
            {
                if (i + 1 < equipos.Count)
                {
                    var partido = new Partido
                    {
                        TorneoId = torneoId,
                        EquipoLocalId = equipos[i],
                        EquipoVisitanteId = equipos[i + 1],
                        FechaHora = fecha,
                        Fase = fase,
                        Jugado = false
                    };

                    _context.Partidos.Add(partido);
                    fecha = fecha.AddDays(3);
                }
            }
        }

        [HttpGet("{id}/tabla-posiciones")]
        public async Task<ActionResult<IEnumerable<Posicion>>> GetTablaPosiciones(int id)
        {
            var torneo = await _context.Torneos.FindAsync(id);
            if (torneo == null)
                return NotFound();

            var inscripciones = await _context.Inscripciones
                .Where(i => i.TorneoId == id)
                .Include(i => i.Equipo)
                .ToListAsync();

            var partidos = await _context.Partidos
                .Where(p => p.TorneoId == id && p.Jugado)
                .ToListAsync();

            var posiciones = new List<Posicion>();

            foreach (var inscripcion in inscripciones)
            {
                var partidosEquipo = partidos.Where(p =>
                    p.EquipoLocalId == inscripcion.EquipoId ||
                    p.EquipoVisitanteId == inscripcion.EquipoId).ToList();

                var posicion = new Posicion
                {
                    EquipoId = inscripcion.EquipoId,
                    NombreEquipo = inscripcion.Equipo?.Nombre ?? "",
                    Grupo = inscripcion.Grupo,
                    PartidosJugados = partidosEquipo.Count
                };

                foreach (var partido in partidosEquipo)
                {
                    bool esLocal = partido.EquipoLocalId == inscripcion.EquipoId;
                    int golesFavor = esLocal ? partido.GolesLocal ?? 0 : partido.GolesVisitante ?? 0;
                    int golesContra = esLocal ? partido.GolesVisitante ?? 0 : partido.GolesLocal ?? 0;

                    posicion.GolesFavor += golesFavor;
                    posicion.GolesContra += golesContra;

                    if (golesFavor > golesContra)
                    {
                        posicion.Ganados++;
                        posicion.Puntos += 3;
                    }
                    else if (golesFavor == golesContra)
                    {
                        posicion.Empatados++;
                        posicion.Puntos += 1;
                    }
                    else
                    {
                        posicion.Perdidos++;
                    }
                }

                posicion.DiferenciaGoles = posicion.GolesFavor - posicion.GolesContra;
                posiciones.Add(posicion);
            }

            return posiciones
                .OrderByDescending(p => p.Puntos)
                .ThenByDescending(p => p.DiferenciaGoles)
                .ThenByDescending(p => p.GolesFavor)
                .ToList();
        }

        [HttpGet("{id}/goleadores")]
        public async Task<ActionResult> GetGoleadores(int id)
        {
            var goleadores = await _context.Goles
                .Where(g => g.Partido!.TorneoId == id)
                .GroupBy(g => new { g.JugadorId, g.Jugador!.Nombre })
                .Select(g => new
                {
                    JugadorId = g.Key.JugadorId,
                    NombreJugador = g.Key.Nombre,
                    Goles = g.Count()
                })
                .OrderByDescending(g => g.Goles)
                .ToListAsync();

            return Ok(goleadores);
        }

        [HttpGet("{id}/equipos-tarjetas")]
        public async Task<ActionResult> GetEquiposMasTarjetas(int id)
        {
            var tarjetas = await _context.Tarjetas
                .Where(t => t.Partido!.TorneoId == id)
                .Include(t => t.Jugador)
                    .ThenInclude(j => j!.Equipo)
                .GroupBy(t => new { t.Jugador!.EquipoId, t.Jugador.Equipo!.Nombre })
                .Select(g => new
                {
                    EquipoId = g.Key.EquipoId,
                    NombreEquipo = g.Key.Nombre,
                    Amarillas = g.Count(t => t.Tipo == "Amarilla"),
                    Rojas = g.Count(t => t.Tipo == "Roja"),
                    Total = g.Count()
                })
                .OrderByDescending(g => g.Total)
                .ToListAsync();

            return Ok(tarjetas);
        }

        [HttpGet("{id}/clasificados")]
        public async Task<ActionResult> GetClasificados(int id)
        {
            var torneo = await _context.Torneos.FindAsync(id);
            if (torneo == null)
                return NotFound();

            if (torneo.Tipo != "Mixto")
                return BadRequest("Esta consulta solo aplica para torneos tipo Mixto");

            var clasificados = new List<object>();

            for (int grupo = 1; grupo <= 4; grupo++)
            {
                var inscripciones = await _context.Inscripciones
                    .Where(i => i.TorneoId == id && i.Grupo == grupo)
                    .Include(i => i.Equipo)
                    .ToListAsync();

                var partidos = await _context.Partidos
                    .Where(p => p.TorneoId == id && p.Grupo == grupo && p.Jugado)
                    .ToListAsync();

                var posiciones = CalcularPosicionesGrupo(inscripciones, partidos);
                var top2 = posiciones.Take(2).ToList();

                clasificados.Add(new
                {
                    Grupo = grupo,
                    Clasificados = top2
                });
            }

            return Ok(clasificados);
        }

        private List<Posicion> CalcularPosicionesGrupo(List<Inscripcion> inscripciones, List<Partido> partidos)
        {
            var posiciones = new List<Posicion>();

            foreach (var inscripcion in inscripciones)
            {
                var partidosEquipo = partidos.Where(p =>
                    p.EquipoLocalId == inscripcion.EquipoId ||
                    p.EquipoVisitanteId == inscripcion.EquipoId).ToList();

                var posicion = new Posicion
                {
                    EquipoId = inscripcion.EquipoId,
                    NombreEquipo = inscripcion.Equipo?.Nombre ?? "",
                    Grupo = inscripcion.Grupo,
                    PartidosJugados = partidosEquipo.Count
                };

                foreach (var partido in partidosEquipo)
                {
                    bool esLocal = partido.EquipoLocalId == inscripcion.EquipoId;
                    int golesFavor = esLocal ? partido.GolesLocal ?? 0 : partido.GolesVisitante ?? 0;
                    int golesContra = esLocal ? partido.GolesVisitante ?? 0 : partido.GolesLocal ?? 0;

                    posicion.GolesFavor += golesFavor;
                    posicion.GolesContra += golesContra;

                    if (golesFavor > golesContra)
                    {
                        posicion.Ganados++;
                        posicion.Puntos += 3;
                    }
                    else if (golesFavor == golesContra)
                    {
                        posicion.Empatados++;
                        posicion.Puntos += 1;
                    }
                    else
                    {
                        posicion.Perdidos++;
                    }
                }

                posicion.DiferenciaGoles = posicion.GolesFavor - posicion.GolesContra;
                posiciones.Add(posicion);
            }

            return posiciones
                .OrderByDescending(p => p.Puntos)
                .ThenByDescending(p => p.DiferenciaGoles)
                .ThenByDescending(p => p.GolesFavor)
                .ToList();
        }

        [HttpPost("{id}/avanzar-fase")]
        public async Task<ActionResult> AvanzarFase(int id)
        {
            var torneo = await _context.Torneos.FindAsync(id);
            if (torneo == null)
                return NotFound();

            if (torneo.Tipo != "Mixto")
                return BadRequest("Esta acción solo aplica para torneos tipo Mixto");

            // Verificar que todos los partidos de grupos estén jugados
            var partidosGrupos = await _context.Partidos
                .Where(p => p.TorneoId == id && p.Fase == "Grupos")
                .ToListAsync();

            if (partidosGrupos.Any(p => !p.Jugado))
                return BadRequest("Deben jugarse todos los partidos de grupos antes de avanzar");

            // Obtener clasificados
            var clasificados = new List<int>();

            for (int grupo = 1; grupo <= 4; grupo++)
            {
                var inscripciones = await _context.Inscripciones
                    .Where(i => i.TorneoId == id && i.Grupo == grupo)
                    .ToListAsync();

                var partidos = await _context.Partidos
                    .Where(p => p.TorneoId == id && p.Grupo == grupo && p.Jugado)
                    .ToListAsync();

                var posiciones = CalcularPosicionesGrupo(inscripciones, partidos);
                var top2 = posiciones.Take(2).Select(p => p.EquipoId).ToList();
                clasificados.AddRange(top2);
            }

            // Generar cuartos de final
            var ultimoPartido = partidosGrupos.Max(p => p.FechaHora);
            var fechaCuartos = ultimoPartido.AddDays(7);

            GenerarEliminacionDirecta(id, clasificados, "Cuartos", fechaCuartos);
            await _context.SaveChangesAsync();

            return Ok("Cuartos de final generados exitosamente");
        }
    }
}