using System.Net.Http.Json;
using System.Text.Json;

namespace TorneosDeportivos.Consola
{
    class Program
    {
        private static readonly HttpClient client = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });
        private static string baseUrl = "https://localhost:7131"; // Cambia esto por tu URL de Render

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== SIMULACIÓN COMPLETA: COPA PRIMAVERA 2024 ===\n");

            try
            {
                // 1. Crear equipos
                Console.WriteLine("PASO 1: Creando 16 equipos...");
                var equiposIds = await CrearEquipos();
                Console.WriteLine($"✓ {equiposIds.Count} equipos creados\n");

                // 2. Crear jugadores para cada equipo
                Console.WriteLine("PASO 2: Creando jugadores para cada equipo...");
                var jugadoresIds = await CrearJugadores(equiposIds);
                Console.WriteLine($"✓ {jugadoresIds.Count} jugadores creados\n");

                // 3. Crear torneo
                Console.WriteLine("PASO 3: Creando torneo 'Copa Primavera 2024'...");
                int torneoId = await CrearTorneo();
                Console.WriteLine($"✓ Torneo creado con ID: {torneoId}\n");

                // 4. Inscribir equipos al torneo
                Console.WriteLine("PASO 4: Inscribiendo 16 equipos al torneo...");
                await InscribirEquipos(torneoId, equiposIds);
                Console.WriteLine("✓ Equipos inscritos\n");

                // 5. Iniciar torneo (genera calendario fase de grupos)
                Console.WriteLine("PASO 5: Iniciando torneo (generando calendario de fase de grupos)...");
                await IniciarTorneo(torneoId);
                Console.WriteLine("✓ Torneo iniciado - Calendario de grupos generado\n");

                // 6. Obtener y mostrar partidos de grupos
                var partidosGrupos = await ObtenerPartidosPorTorneo(torneoId);
                Console.WriteLine($"✓ Se generaron {partidosGrupos.Count} partidos en fase de grupos\n");

                // 7. Registrar resultados de TODOS los partidos de grupos
                Console.WriteLine("PASO 6: Registrando resultados de fase de grupos...");
                await RegistrarResultadosGrupos(partidosGrupos, jugadoresIds);
                Console.WriteLine("✓ Todos los partidos de grupos completados\n");

                // 8. Mostrar tabla de posiciones por grupo
                Console.WriteLine("PASO 7: Mostrando tablas de posiciones...");
                await MostrarTablasPosiciones(torneoId);

                // 9. Avanzar a eliminación directa
                Console.WriteLine("\nPASO 8: Avanzando a fase de eliminación directa...");
                await AvanzarAEliminatoria(torneoId);
                Console.WriteLine("✓ Cuartos de final generados\n");

                // 10. Registrar cuartos de final
                Console.WriteLine("PASO 9: Registrando resultados de Cuartos de Final...");
                var partidosCuartos = await ObtenerPartidosPorFase(torneoId, "Cuartos");
                await RegistrarResultadosEliminatoria(partidosCuartos, jugadoresIds);
                Console.WriteLine("✓ Cuartos de final completados\n");

                // Esperar a que se generen las semis
                await Task.Delay(2000);

                // 11. Registrar semifinales
                Console.WriteLine("PASO 10: Registrando resultados de Semifinales...");
                var partidosSemis = await ObtenerPartidosPorFase(torneoId, "Semis");
                await RegistrarResultadosEliminatoria(partidosSemis, jugadoresIds);
                Console.WriteLine("✓ Semifinales completadas\n");

                // Esperar a que se genere la final
                await Task.Delay(2000);

                // 12. Registrar final
                Console.WriteLine("PASO 11: Registrando resultado de la FINAL...");
                var partidosFinal = await ObtenerPartidosPorFase(torneoId, "Final");
                await RegistrarResultadosEliminatoria(partidosFinal, jugadoresIds);
                Console.WriteLine("✓ Final completada\n");

                // 13. Consultar campeón
                Console.WriteLine("\n========================================");
                Console.WriteLine("PASO 12: Consultando el CAMPEÓN...");
                await MostrarCampeon(torneoId);

                // 14. Mostrar tabla de goleadores
                Console.WriteLine("\n========================================");
                Console.WriteLine("PASO 13: Tabla de Goleadores del Torneo");
                await MostrarGoleadores(torneoId);

                // 15. Mostrar historial entre dos equipos
                Console.WriteLine("\n========================================");
                Console.WriteLine("PASO 14: Historial de enfrentamientos");
                await MostrarHistorial(equiposIds[0], equiposIds[1]);

                Console.WriteLine("\n========================================");
                Console.WriteLine("✓✓✓ SIMULACIÓN COMPLETADA EXITOSAMENTE ✓✓✓");
                Console.WriteLine("========================================\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ ERROR: {ex.Message}");
                Console.WriteLine($"Detalles: {ex.InnerException?.Message}");
            }
        }

        static async Task<List<int>> CrearEquipos()
        {
            var equiposIds = new List<int>();
            string[] nombresEquipos = {
                "Águilas FC", "Tigres Unidos", "Leones Dorados", "Pumas Reales",
                "Halcones FC", "Jaguares SC", "Búfalos United", "Lobos FC",
                "Cóndores SC", "Panteras FC", "Zorros United", "Osos FC",
                "Delfines SC", "Tiburones FC", "Dragones United", "Fénix SC"
            };

            foreach (var nombre in nombresEquipos)
            {
                var dto = new { Nombre = nombre, Ciudad = "Ciudad Deportiva" };
                var response = await client.PostAsJsonAsync($"{baseUrl}/api/equipos", dto);
                response.EnsureSuccessStatusCode();

                var equipo = await response.Content.ReadFromJsonAsync<EquipoResponse>();
                equiposIds.Add(equipo.Id);
                Console.WriteLine($"  - {nombre} creado");
            }

            return equiposIds;
        }

        static async Task<List<int>> CrearJugadores(List<int> equiposIds)
        {
            var jugadoresIds = new List<int>();
            var random = new Random();
            string[] posiciones = { "Portero", "Defensa", "Mediocampista", "Delantero" };
            string[] nombres = {
                "Carlos", "Miguel", "Juan", "Pedro", "Luis", "Diego", "Fernando",
                "Ricardo", "Andrés", "Roberto", "Manuel", "Jorge"
            };

            foreach (var equipoId in equiposIds)
            {
                // Crear 11 jugadores por equipo
                for (int i = 0; i < 11; i++)
                {
                    var dto = new
                    {
                        Nombre = $"{nombres[random.Next(nombres.Length)]} {random.Next(100, 999)}",
                        Edad = random.Next(18, 35),
                        Posicion = posiciones[random.Next(posiciones.Length)],
                        EquipoId = equipoId
                    };

                    var response = await client.PostAsJsonAsync($"{baseUrl}/api/jugadores", dto);
                    response.EnsureSuccessStatusCode();

                    var jugador = await response.Content.ReadFromJsonAsync<JugadorResponse>();
                    jugadoresIds.Add(jugador.Id);
                }
            }

            return jugadoresIds;
        }

        static async Task<int> CrearTorneo()
        {
            var dto = new
            {
                Nombre = "Copa Primavera 2024",
                Tipo = "Mixto",
                FechaInicio = DateTime.Now,
                FechaFin = DateTime.Now.AddMonths(3)
            };

            var response = await client.PostAsJsonAsync($"{baseUrl}/api/torneos", dto);
            response.EnsureSuccessStatusCode();

            var torneo = await response.Content.ReadFromJsonAsync<TorneoResponse>();
            return torneo.Id;
        }

        static async Task InscribirEquipos(int torneoId, List<int> equiposIds)
        {
            foreach (var equipoId in equiposIds)
            {
                var dto = new { EquipoId = equipoId };
                var response = await client.PostAsJsonAsync($"{baseUrl}/api/torneos/{torneoId}/inscribir", dto);
                response.EnsureSuccessStatusCode();
            }
        }

        static async Task IniciarTorneo(int torneoId)
        {
            var response = await client.PostAsync($"{baseUrl}/api/torneos/{torneoId}/iniciar", null);
            response.EnsureSuccessStatusCode();
        }

        static async Task<List<PartidoResponse>> ObtenerPartidosPorTorneo(int torneoId)
        {
            var response = await client.GetAsync($"{baseUrl}/api/partidos/torneo/{torneoId}");
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<PartidoResponse>>();
        }

        static async Task<List<PartidoResponse>> ObtenerPartidosPorFase(int torneoId, string fase)
        {
            var partidos = await ObtenerPartidosPorTorneo(torneoId);
            return partidos.Where(p => p.Fase == fase && !p.Jugado).ToList();
        }

        static async Task RegistrarResultadosGrupos(List<PartidoResponse> partidos, List<int> jugadoresIds)
        {
            var random = new Random();
            int contador = 0;

            foreach (var partido in partidos.Where(p => p.Fase == "Grupos"))
            {
                var golesLocal = random.Next(0, 4);
                var golesVisitante = random.Next(0, 4);

                var goles = new List<object>();
                var totalGoles = golesLocal + golesVisitante;

                // Crear lista de goles con jugadores aleatorios
                for (int i = 0; i < totalGoles; i++)
                {
                    goles.Add(new
                    {
                        JugadorId = jugadoresIds[random.Next(jugadoresIds.Count)],
                        Minuto = random.Next(1, 90)
                    });
                }

                var dto = new
                {
                    GolesLocal = golesLocal,
                    GolesVisitante = golesVisitante,
                    Goles = goles,
                    Tarjetas = new List<object>(),
                    DefinidoPorPenales = false
                };

                var response = await client.PostAsJsonAsync($"{baseUrl}/api/partidos/{partido.Id}/resultado", dto);
                response.EnsureSuccessStatusCode();

                contador++;
                if (contador % 4 == 0)
                    Console.WriteLine($"  {contador} partidos registrados...");
            }
        }

        static async Task RegistrarResultadosEliminatoria(List<PartidoResponse> partidos, List<int> jugadoresIds)
        {
            var random = new Random();

            foreach (var partido in partidos)
            {
                int golesLocal, golesVisitante;
                bool penales = false;

                // Asegurar que haya un ganador
                do
                {
                    golesLocal = random.Next(0, 4);
                    golesVisitante = random.Next(0, 4);

                    if (golesLocal == golesVisitante)
                    {
                        penales = true;
                        // Definir ganador por penales
                        if (random.Next(2) == 0)
                            golesLocal++;
                        else
                            golesVisitante++;
                    }
                } while (golesLocal == golesVisitante);

                var goles = new List<object>();
                var totalGoles = golesLocal + golesVisitante;

                for (int i = 0; i < totalGoles; i++)
                {
                    goles.Add(new
                    {
                        JugadorId = jugadoresIds[random.Next(jugadoresIds.Count)],
                        Minuto = random.Next(1, 90)
                    });
                }

                var dto = new
                {
                    GolesLocal = golesLocal,
                    GolesVisitante = golesVisitante,
                    Goles = goles,
                    Tarjetas = new List<object>(),
                    DefinidoPorPenales = penales
                };

                var response = await client.PostAsJsonAsync($"{baseUrl}/api/partidos/{partido.Id}/resultado", dto);
                response.EnsureSuccessStatusCode();

                Console.WriteLine($"  {partido.EquipoLocal?.Nombre} {golesLocal} - {golesVisitante} {partido.EquipoVisitante?.Nombre}{(penales ? " (Penales)" : "")}");
            }
        }

        static async Task MostrarTablasPosiciones(int torneoId)
        {
            for (int grupo = 1; grupo <= 4; grupo++)
            {
                var response = await client.GetAsync($"{baseUrl}/api/torneos/{torneoId}/posiciones?grupo={grupo}");
                response.EnsureSuccessStatusCode();

                var posiciones = await response.Content.ReadFromJsonAsync<List<PosicionResponse>>();

                Console.WriteLine($"\n  GRUPO {grupo}:");
                Console.WriteLine("  Equipo                    PJ  G  E  P  GF  GC  DG  PTS");
                Console.WriteLine("  --------------------------------------------------------");

                foreach (var pos in posiciones)
                {
                    Console.WriteLine($"  {pos.NombreEquipo,-24} {pos.PartidosJugados,2} {pos.Ganados,2} {pos.Empatados,2} {pos.Perdidos,2} {pos.GolesFavor,3} {pos.GolesContra,3} {pos.DiferenciaGoles,3} {pos.Puntos,4}");
                }
            }
        }

        static async Task AvanzarAEliminatoria(int torneoId)
        {
            var response = await client.PostAsync($"{baseUrl}/api/torneos/{torneoId}/avanzar-eliminatoria", null);
            response.EnsureSuccessStatusCode();
        }

        static async Task MostrarCampeon(int torneoId)
        {
            var response = await client.GetAsync($"{baseUrl}/api/torneos/{torneoId}/campeon");
            response.EnsureSuccessStatusCode();

            var resultado = await response.Content.ReadFromJsonAsync<JsonElement>();
            var campeon = resultado.GetProperty("campeon").GetString();

            Console.WriteLine($"\n  🏆 CAMPEÓN: {campeon} 🏆");
        }

        static async Task MostrarGoleadores(int torneoId)
        {
            var response = await client.GetAsync($"{baseUrl}/api/torneos/{torneoId}/goleadores");
            response.EnsureSuccessStatusCode();

            var goleadores = await response.Content.ReadFromJsonAsync<List<GoleadorResponse>>();

            Console.WriteLine("\n  Jugador                    Equipo                  Goles");
            Console.WriteLine("  --------------------------------------------------------");

            int posicion = 1;
            foreach (var gol in goleadores.Take(10))
            {
                Console.WriteLine($"  {posicion}. {gol.NombreJugador,-24} {gol.NombreEquipo,-22} {gol.TotalGoles}");
                posicion++;
            }
        }

        static async Task MostrarHistorial(int equipo1Id, int equipo2Id)
        {
            var response = await client.GetAsync($"{baseUrl}/api/equipos/historial/{equipo1Id}/{equipo2Id}");
            response.EnsureSuccessStatusCode();

            var historial = await response.Content.ReadFromJsonAsync<List<HistorialResponse>>();

            if (historial.Count == 0)
            {
                Console.WriteLine("\n  No hay enfrentamientos previos entre estos equipos.");
                return;
            }

            Console.WriteLine($"\n  Historial entre equipos:");
            Console.WriteLine("  --------------------------------------------------------");

            foreach (var partido in historial)
            {
                Console.WriteLine($"  {partido.FechaHora:dd/MM/yyyy} - {partido.Torneo}");
                Console.WriteLine($"  {partido.EquipoLocal} {partido.GolesLocal} - {partido.GolesVisitante} {partido.EquipoVisitante}");
                Console.WriteLine($"  Ganador: {partido.Ganador}\n");
            }
        }
    }

    // DTOs para respuestas
    public class EquipoResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
    }

    public class JugadorResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
    }

    public class TorneoResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
    }

    public class PartidoResponse
    {
        public int Id { get; set; }
        public string Fase { get; set; }
        public bool Jugado { get; set; }
        public EquipoResponse EquipoLocal { get; set; }
        public EquipoResponse EquipoVisitante { get; set; }
    }

    public class PosicionResponse
    {
        public string NombreEquipo { get; set; }
        public int PartidosJugados { get; set; }
        public int Ganados { get; set; }
        public int Empatados { get; set; }
        public int Perdidos { get; set; }
        public int GolesFavor { get; set; }
        public int GolesContra { get; set; }
        public int DiferenciaGoles { get; set; }
        public int Puntos { get; set; }
    }

    public class GoleadorResponse
    {
        public string NombreJugador { get; set; }
        public string NombreEquipo { get; set; }
        public int TotalGoles { get; set; }
    }

    public class HistorialResponse
    {
        public string Torneo { get; set; }
        public DateTime FechaHora { get; set; }
        public string EquipoLocal { get; set; }
        public string EquipoVisitante { get; set; }
        public int? GolesLocal { get; set; }
        public int? GolesVisitante { get; set; }
        public string Ganador { get; set; }
    }
}