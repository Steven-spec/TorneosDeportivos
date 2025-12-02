using Microsoft.EntityFrameworkCore;
using TorneosDeportivos.Data;

namespace TorneosDeportivos.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ✅ CONFIGURAR Npgsql ANTES DE TODO (IMPORTANTE)
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            // SERVICIOS BÁSICOS Y CONFIGURACIÓN JSON
            builder.Services
                .AddControllers()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling =
                        Newtonsoft.Json.ReferenceLoopHandling.Ignore;
                    options.SerializerSettings.NullValueHandling =
                        Newtonsoft.Json.NullValueHandling.Ignore;
                });

            builder.Services.AddEndpointsApiExplorer();

            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
                {
                    Title = "Torneos Deportivos API",
                    Version = "v1",
                    Description = "API para gestión de torneos de fútbol"
                });
            });

            // ✅ CORS - IMPORTANTE PARA LA CONSOLA
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            // ✅ BASE DE DATOS PostgreSQL
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(
                    builder.Configuration.GetConnectionString("ApplicationDbContext.postgres")
                    ?? throw new InvalidOperationException("Connection string 'ApplicationDbContext.postgres' not found.")
                )
            );

            var app = builder.Build();

            // ✅ APLICAR MIGRACIONES AUTOMÁTICAMENTE
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<ApplicationDbContext>();
                    context.Database.Migrate();
                    Console.WriteLine("✓ Base de datos actualizada correctamente");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error al aplicar migraciones: {ex.Message}");
                    Console.WriteLine($"   Detalles: {ex.InnerException?.Message}");
                }
            }

            // SWAGGER SIEMPRE ACTIVADO
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Torneos API v1");
                c.RoutePrefix = "swagger";
            });

            // ✅ HABILITAR CORS
            app.UseCors("AllowAll");

            // MIDDLEWARE GLOBAL DE MANEJO DE ERRORES
            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";

                    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
                    if (error != null)
                    {
                        var ex = error.Error;
                        await context.Response.WriteAsJsonAsync(new
                        {
                            error = ex.Message,
                            details = ex.InnerException?.Message
                        });

                        Console.WriteLine($"❌ Error: {ex.Message}");
                        if (ex.InnerException != null)
                        {
                            Console.WriteLine($"   Inner: {ex.InnerException.Message}");
                        }
                    }
                });
            });

            // NO USAR HTTPS REDIRECTION EN DESARROLLO
            // app.UseHttpsRedirection();

            app.UseAuthorization();
            app.MapControllers();

            // ✅ MENSAJE DE INICIO
            app.Lifetime.ApplicationStarted.Register(() =>
            {
                Console.WriteLine("\n╔════════════════════════════════════════════════════╗");
                Console.WriteLine("║   🏆 TORNEOS DEPORTIVOS API - INICIADA 🏆         ║");
                Console.WriteLine("╚════════════════════════════════════════════════════╝");

                var urls = ((ICollection<string>)app.Urls).ToList();
                foreach (var url in urls)
                {
                    Console.WriteLine($"\n📍 API disponible en: {url}");
                    Console.WriteLine($"📚 Swagger UI: {url}/swagger");
                }

                Console.WriteLine($"✅ Base de datos: PostgreSQL");
                Console.WriteLine($"🔧 Npgsql Timestamp: Legacy Mode Enabled");
                Console.WriteLine($"\n🚀 Presiona Ctrl+C para detener\n");
            });

            app.Run();
        }
    }
}