using System;
using System.Threading;
using System.Threading.Tasks;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using BibliotecaApp.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace BibliotecaApp.SyncService
{
    /// <summary>
    /// Servicio en segundo plano que ejecuta la sincronización periódica entre la base de datos
    /// local y Supabase (nube). Se ejecuta cada N minutos según la configuración.
    ///
    /// Flujo:
    ///   1. Detecta conexión a internet.
    ///   2. Si hay conexión, ejecuta sincronización bidireccional.
    ///   3. Registra el resultado en la tabla RegistrosSincronizacion.
    ///   4. Espera el intervalo configurado y repite.
    /// </summary>
    public class SyncBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SyncBackgroundService> _logger;
        private readonly IConfiguration _configuration;

        public SyncBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<SyncBackgroundService> logger,
            IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalMinutes = _configuration.GetValue<int>("SyncSettings:IntervalMinutes", 5);
            _logger.LogInformation("[SyncBG] Servicio de sincronización iniciado. Intervalo: {Min} minutos.", intervalMinutes);

            // Espera inicial para no ejecutar inmediatamente al arrancar
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await EjecutarCicloSincronizacionAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
            }

            _logger.LogInformation("[SyncBG] Servicio de sincronización detenido.");
        }

        private async Task EjecutarCicloSincronizacionAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();
            var localDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var registro = new RegistroSincronizacion
            {
                FechaInicio = DateTime.UtcNow,
                Direccion = DireccionSincronizacion.Bidireccional
            };

            try
            {
                _logger.LogInformation("[SyncBG] Verificando conexión a internet...");
                var hayConexion = await syncService.VerificarConexionInternetAsync();

                if (!hayConexion)
                {
                    _logger.LogWarning("[SyncBG] Sin conexión a internet. Sincronización omitida.");
                    return;
                }

                _logger.LogInformation("[SyncBG] Conexión disponible. Iniciando sincronización bidireccional...");
                await syncService.SincronizarBidireccionalAsync(cancellationToken);

                registro.Exitoso = true;
                registro.FechaFin = DateTime.UtcNow;
                _logger.LogInformation("[SyncBG] Sincronización completada exitosamente.");
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("[SyncBG] Sincronización cancelada por señal de parada.");
                registro.Exitoso = false;
                registro.MensajeError = "Operación cancelada.";
                registro.FechaFin = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[SyncBG] Error durante la sincronización.");
                registro.Exitoso = false;
                registro.MensajeError = ex.Message.Length > 900 ? ex.Message[..900] : ex.Message;
                registro.FechaFin = DateTime.UtcNow;
            }
            finally
            {
                try
                {
                    localDb.RegistrosSincronizacion.Add(registro);
                    await localDb.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[SyncBG] No se pudo guardar el registro de sincronización.");
                }
            }
        }
    }
}
