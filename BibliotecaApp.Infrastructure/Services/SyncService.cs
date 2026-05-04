using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using BibliotecaApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BibliotecaApp.Infrastructure.Services
{
    /// <summary>
    /// Implementación del servicio de sincronización bidireccional entre la base de datos
    /// local (PostgreSQL) y la base de datos en la nube (Supabase/PostgreSQL).
    ///
    /// Estrategia: el servidor local es la fuente principal de escritura.
    /// La sincronización se realiza en dos pasos:
    ///   1. Local → Nube: sube registros no sincronizados.
    ///   2. Nube → Local: descarga registros modificados en la nube que no existen localmente.
    ///
    /// Para evitar duplicados se compara por ID. Los registros eliminados lógicamente
    /// también se propagan.
    /// </summary>
    public class SyncService : ISyncService
    {
        private readonly ApplicationDbContext _localDb;
        private readonly CloudDbContext _cloudDb;
        private readonly ILogger<SyncService> _logger;

        public SyncService(
            ApplicationDbContext localDb,
            CloudDbContext cloudDb,
            ILogger<SyncService> logger)
        {
            _localDb = localDb;
            _cloudDb = cloudDb;
            _logger = logger;
        }

        public async Task<bool> VerificarConexionInternetAsync()
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var response = await client.GetAsync("https://www.google.com");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task SincronizarLocalANubeAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("[Sync] Iniciando sincronización Local → Nube...");
            int subidos = 0;

            try
            {
                // ── Usuarios ──────────────────────────────────────────────
                var usuariosLocales = await _localDb.Usuarios.IgnoreQueryFilters()
                    .Where(u => !u.SincronizadoEnNube)
                    .ToListAsync(cancellationToken);

                foreach (var u in usuariosLocales)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var enNube = await _cloudDb.Usuarios.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == u.Id, cancellationToken);

                    if (enNube == null)
                        _cloudDb.Usuarios.Add(ClonarUsuario(u));
                    else
                        ActualizarUsuarioNube(enNube, u);

                    u.SincronizadoEnNube = true;
                    u.UltimaSincronizacion = DateTime.UtcNow;
                    subidos++;
                }

                // ── Libros ────────────────────────────────────────────────
                var librosLocales = await _localDb.Libros.IgnoreQueryFilters()
                    .Where(l => !l.SincronizadoEnNube)
                    .ToListAsync(cancellationToken);

                foreach (var l in librosLocales)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var enNube = await _cloudDb.Libros.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == l.Id, cancellationToken);

                    if (enNube == null)
                        _cloudDb.Libros.Add(ClonarLibro(l));
                    else
                        ActualizarLibroNube(enNube, l);

                    l.SincronizadoEnNube = true;
                    l.UltimaSincronizacion = DateTime.UtcNow;
                    subidos++;
                }

                // ── Préstamos ─────────────────────────────────────────────
                var prestamosLocales = await _localDb.Prestamos.IgnoreQueryFilters()
                    .Where(p => !p.SincronizadoEnNube)
                    .ToListAsync(cancellationToken);

                foreach (var p in prestamosLocales)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var enNube = await _cloudDb.Prestamos.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == p.Id, cancellationToken);

                    if (enNube == null)
                        _cloudDb.Prestamos.Add(ClonarPrestamo(p));
                    else
                        ActualizarPrestamoNube(enNube, p);

                    p.SincronizadoEnNube = true;
                    p.UltimaSincronizacion = DateTime.UtcNow;
                    subidos++;
                }

                await _cloudDb.SaveChangesAsync(cancellationToken);
                await _localDb.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("[Sync] Local → Nube completado. Registros subidos: {Count}", subidos);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("[Sync] Sincronización Local → Nube cancelada.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Sync] Error en sincronización Local → Nube.");
                throw;
            }
        }

        public async Task SincronizarNubeALocalAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("[Sync] Iniciando sincronización Nube → Local...");
            int descargados = 0;

            try
            {
                // ── Usuarios ──────────────────────────────────────────────
                var usuariosNube = await _cloudDb.Usuarios.IgnoreQueryFilters()
                    .ToListAsync(cancellationToken);

                foreach (var u in usuariosNube)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var local = await _localDb.Usuarios.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == u.Id, cancellationToken);

                    if (local == null)
                    {
                        _localDb.Usuarios.Add(ClonarUsuario(u, sincronizado: true));
                        descargados++;
                    }
                    // Si existe localmente, el local tiene prioridad (no se sobreescribe)
                }

                // ── Libros ────────────────────────────────────────────────
                var librosNube = await _cloudDb.Libros.IgnoreQueryFilters()
                    .ToListAsync(cancellationToken);

                foreach (var l in librosNube)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var local = await _localDb.Libros.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == l.Id, cancellationToken);

                    if (local == null)
                    {
                        _localDb.Libros.Add(ClonarLibro(l, sincronizado: true));
                        descargados++;
                    }
                }

                // ── Préstamos ─────────────────────────────────────────────
                var prestamosNube = await _cloudDb.Prestamos.IgnoreQueryFilters()
                    .ToListAsync(cancellationToken);

                foreach (var p in prestamosNube)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var local = await _localDb.Prestamos.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Id == p.Id, cancellationToken);

                    if (local == null)
                    {
                        _localDb.Prestamos.Add(ClonarPrestamo(p, sincronizado: true));
                        descargados++;
                    }
                }

                await _localDb.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("[Sync] Nube → Local completado. Registros descargados: {Count}", descargados);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("[Sync] Sincronización Nube → Local cancelada.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Sync] Error en sincronización Nube → Local.");
                throw;
            }
        }

        public async Task SincronizarBidireccionalAsync(CancellationToken cancellationToken = default)
        {
            await SincronizarLocalANubeAsync(cancellationToken);
            await SincronizarNubeALocalAsync(cancellationToken);
        }

        // ── CLONACIÓN DE ENTIDADES ────────────────────────────────────────

        private static Usuario ClonarUsuario(Usuario u, bool sincronizado = false) => new()
        {
            Id = u.Id,
            Nombre = u.Nombre,
            Apellido = u.Apellido,
            CorreoInstitucional = u.CorreoInstitucional,
            PasswordHash = u.PasswordHash,
            Rol = u.Rol,
            Grado = u.Grado,
            ContrasenaEsTemporal = u.ContrasenaEsTemporal,
            Activo = u.Activo,
            FechaCreacion = u.FechaCreacion,
            FechaModificacion = u.FechaModificacion,
            SincronizadoEnNube = sincronizado,
            UltimaSincronizacion = sincronizado ? DateTime.UtcNow : u.UltimaSincronizacion,
            EliminadoLogico = u.EliminadoLogico
        };

        private static void ActualizarUsuarioNube(Usuario destino, Usuario origen)
        {
            destino.Nombre = origen.Nombre;
            destino.Apellido = origen.Apellido;
            destino.PasswordHash = origen.PasswordHash;
            destino.Rol = origen.Rol;
            destino.Grado = origen.Grado;
            destino.ContrasenaEsTemporal = origen.ContrasenaEsTemporal;
            destino.Activo = origen.Activo;
            destino.FechaModificacion = origen.FechaModificacion;
            destino.EliminadoLogico = origen.EliminadoLogico;
            destino.SincronizadoEnNube = true;
            destino.UltimaSincronizacion = DateTime.UtcNow;
        }

        private static Libro ClonarLibro(Libro l, bool sincronizado = false) => new()
        {
            Id = l.Id,
            Titulo = l.Titulo,
            Autor = l.Autor,
            ISBN = l.ISBN,
            Editorial = l.Editorial,
            AnioPublicacion = l.AnioPublicacion,
            Categoria = l.Categoria,
            CantidadTotal = l.CantidadTotal,
            CantidadDisponible = l.CantidadDisponible,
            Activo = l.Activo,
            ContenidoQR = l.ContenidoQR,
            FechaRegistro = l.FechaRegistro,
            FechaModificacion = l.FechaModificacion,
            SincronizadoEnNube = sincronizado,
            UltimaSincronizacion = sincronizado ? DateTime.UtcNow : l.UltimaSincronizacion,
            EliminadoLogico = l.EliminadoLogico
        };

        private static void ActualizarLibroNube(Libro destino, Libro origen)
        {
            destino.Titulo = origen.Titulo;
            destino.Autor = origen.Autor;
            destino.Editorial = origen.Editorial;
            destino.AnioPublicacion = origen.AnioPublicacion;
            destino.Categoria = origen.Categoria;
            destino.CantidadTotal = origen.CantidadTotal;
            destino.CantidadDisponible = origen.CantidadDisponible;
            destino.Activo = origen.Activo;
            destino.ContenidoQR = origen.ContenidoQR;
            destino.FechaModificacion = origen.FechaModificacion;
            destino.EliminadoLogico = origen.EliminadoLogico;
            destino.SincronizadoEnNube = true;
            destino.UltimaSincronizacion = DateTime.UtcNow;
        }

        private static Prestamo ClonarPrestamo(Prestamo p, bool sincronizado = false) => new()
        {
            Id = p.Id,
            UsuarioId = p.UsuarioId,
            LibroId = p.LibroId,
            FechaPrestamo = p.FechaPrestamo,
            FechaDevolucionEsperada = p.FechaDevolucionEsperada,
            FechaDevolucionReal = p.FechaDevolucionReal,
            Estado = p.Estado,
            Observaciones = p.Observaciones,
            ContenidoQR = p.ContenidoQR,
            SincronizadoEnNube = sincronizado,
            UltimaSincronizacion = sincronizado ? DateTime.UtcNow : p.UltimaSincronizacion,
            EliminadoLogico = p.EliminadoLogico
        };

        private static void ActualizarPrestamoNube(Prestamo destino, Prestamo origen)
        {
            destino.FechaDevolucionEsperada = origen.FechaDevolucionEsperada;
            destino.FechaDevolucionReal = origen.FechaDevolucionReal;
            destino.Estado = origen.Estado;
            destino.Observaciones = origen.Observaciones;
            destino.EliminadoLogico = origen.EliminadoLogico;
            destino.SincronizadoEnNube = true;
            destino.UltimaSincronizacion = DateTime.UtcNow;
        }
    }
}
