using System;
using System.Linq;
using System.Threading.Tasks;
using BibliotecaApp.Core.DTOs;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaApp.Web.Controllers
{
    /// <summary>
    /// Controlador exclusivo para administradores (bibliotecarios).
    /// Gestiona préstamos, estudiantes y consultas avanzadas.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrador")]
    public class AdminController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepo;
        private readonly ILibroRepository _libroRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IPasswordService _passwordService;
        private readonly IQrService _qrService;

        public AdminController(
            IUsuarioRepository usuarioRepo,
            ILibroRepository libroRepo,
            IPrestamoRepository prestamoRepo,
            IPasswordService passwordService,
            IQrService qrService)
        {
            _usuarioRepo = usuarioRepo;
            _libroRepo = libroRepo;
            _prestamoRepo = prestamoRepo;
            _passwordService = passwordService;
            _qrService = qrService;
        }

        // ── GESTIÓN DE ESTUDIANTES ─────────────────────────────────────────

        /// <summary>
        /// Lista todos los estudiantes, con opción de filtrar por grado.
        /// </summary>
        [HttpGet("estudiantes")]
        public async Task<IActionResult> ListarEstudiantes([FromQuery] string? grado = null)
        {
            var usuarios = string.IsNullOrWhiteSpace(grado)
                ? (await _usuarioRepo.ObtenerTodosAsync()).Where(u => u.Rol == RolUsuario.Estudiante)
                : await _usuarioRepo.ObtenerPorGradoAsync(grado);

            var prestamosActivos = (await _prestamoRepo.ObtenerActivosAsync()).ToList();

            var resultado = usuarios.Select(u => new UsuarioResumenDTO
            {
                Id = u.Id,
                NombreCompleto = $"{u.Nombre} {u.Apellido}",
                CorreoInstitucional = u.CorreoInstitucional,
                Rol = u.Rol.ToString(),
                Grado = u.Grado,
                ContrasenaEsTemporal = u.ContrasenaEsTemporal,
                TienePrestamosActivos = prestamosActivos.Any(p => p.UsuarioId == u.Id)
            });

            return Ok(resultado);
        }

        /// <summary>
        /// Busca un estudiante por correo institucional.
        /// </summary>
        [HttpGet("estudiantes/buscar")]
        public async Task<IActionResult> BuscarEstudiante([FromQuery] string correo)
        {
            if (string.IsNullOrWhiteSpace(correo))
                return BadRequest(new { mensaje = "El correo es requerido." });

            var usuario = await _usuarioRepo.ObtenerPorCorreoAsync(correo);
            if (usuario == null)
                return NotFound(new { mensaje = "Estudiante no encontrado.", existe = false });

            return Ok(new
            {
                existe = true,
                estudiante = new UsuarioResumenDTO
                {
                    Id = usuario.Id,
                    NombreCompleto = $"{usuario.Nombre} {usuario.Apellido}",
                    CorreoInstitucional = usuario.CorreoInstitucional,
                    Grado = usuario.Grado,
                    ContrasenaEsTemporal = usuario.ContrasenaEsTemporal
                }
            });
        }

        /// <summary>
        /// Lista todos los estudiantes que tienen préstamos activos.
        /// </summary>
        [HttpGet("estudiantes/con-prestamos-activos")]
        public async Task<IActionResult> EstudiantesConPrestamosActivos()
        {
            var usuarios = await _usuarioRepo.ObtenerEstudiantesConPrestamosActivosAsync();
            return Ok(usuarios.Select(u => new
            {
                u.Id,
                NombreCompleto = $"{u.Nombre} {u.Apellido}",
                u.CorreoInstitucional,
                u.Grado,
                PrestamosActivos = u.Prestamos.Select(p => new
                {
                    p.Id,
                    TituloLibro = p.Libro?.Titulo ?? "N/A",
                    p.FechaPrestamo,
                    p.FechaDevolucionEsperada
                })
            }));
        }

        // ── GESTIÓN DE PRÉSTAMOS ───────────────────────────────────────────

        /// <summary>
        /// Registra un nuevo préstamo. Si el estudiante no existe, lo crea automáticamente
        /// con contraseña temporal.
        /// </summary>
        [HttpPost("prestamos")]
        public async Task<IActionResult> RegistrarPrestamo([FromBody] CrearPrestamoDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // 1. Buscar o crear estudiante
            var estudiante = await _usuarioRepo.ObtenerPorCorreoAsync(request.CorreoEstudiante);
            if (estudiante == null)
            {
                if (string.IsNullOrWhiteSpace(request.NombreEstudiante) ||
                    string.IsNullOrWhiteSpace(request.ApellidoEstudiante))
                    return BadRequest(new { mensaje = "El estudiante no existe. Proporcione nombre y apellido para crearlo automáticamente." });

                var contrasenaTemporal = _passwordService.GenerarContrasenaTemporalAleatoria();
                estudiante = new Usuario
                {
                    Nombre = request.NombreEstudiante,
                    Apellido = request.ApellidoEstudiante,
                    CorreoInstitucional = request.CorreoEstudiante.ToLower().Trim(),
                    PasswordHash = _passwordService.HashPassword(contrasenaTemporal),
                    Rol = RolUsuario.Estudiante,
                    Grado = request.GradoEstudiante,
                    ContrasenaEsTemporal = true
                };
                estudiante = await _usuarioRepo.CrearAsync(estudiante);

                // En producción, aquí se enviaría el correo con la contraseña temporal.
                // Por ahora se retorna en la respuesta para el administrador.
                // TODO: Integrar servicio de correo electrónico.
            }

            // 2. Verificar libro disponible
            var libro = await _libroRepo.ObtenerPorIdAsync(request.LibroId);
            if (libro == null || !libro.Activo)
                return NotFound(new { mensaje = "Libro no encontrado." });

            if (libro.CantidadDisponible <= 0)
                return BadRequest(new { mensaje = "No hay ejemplares disponibles de este libro." });

            // 3. Crear préstamo
            var prestamo = new Prestamo
            {
                UsuarioId = estudiante.Id,
                LibroId = libro.Id,
                FechaPrestamo = DateTime.UtcNow,
                FechaDevolucionEsperada = request.FechaDevolucionEsperada
                    ?? DateTime.UtcNow.AddDays(14),
                Estado = EstadoPrestamo.Activo,
                Observaciones = request.Observaciones,
                ContenidoQR = _qrService.ContenidoQrPrestamo(0) // Se actualiza tras guardar
            };

            prestamo = await _prestamoRepo.CrearAsync(prestamo);

            // 4. Actualizar ContenidoQR con el ID real
            prestamo.ContenidoQR = _qrService.ContenidoQrPrestamo(prestamo.Id);
            await _prestamoRepo.ActualizarAsync(prestamo);

            // 5. Reducir disponibilidad del libro
            libro.CantidadDisponible--;
            await _libroRepo.ActualizarAsync(libro);

            return CreatedAtAction(nameof(ObtenerPrestamo), new { id = prestamo.Id },
                new PrestamoResumenDTO
                {
                    Id = prestamo.Id,
                    NombreEstudiante = $"{estudiante.Nombre} {estudiante.Apellido}",
                    CorreoEstudiante = estudiante.CorreoInstitucional,
                    GradoEstudiante = estudiante.Grado,
                    TituloLibro = libro.Titulo,
                    AutorLibro = libro.Autor,
                    FechaPrestamo = prestamo.FechaPrestamo,
                    FechaDevolucionEsperada = prestamo.FechaDevolucionEsperada,
                    Estado = prestamo.Estado.ToString(),
                    ContenidoQR = prestamo.ContenidoQR
                });
        }

        /// <summary>
        /// Obtiene un préstamo específico por ID.
        /// </summary>
        [HttpGet("prestamos/{id}")]
        public async Task<IActionResult> ObtenerPrestamo(int id)
        {
            var prestamo = await _prestamoRepo.ObtenerPorIdAsync(id);
            if (prestamo == null)
                return NotFound();

            return Ok(MapearPrestamoResumen(prestamo));
        }

        /// <summary>
        /// Lista todos los préstamos (activos e históricos).
        /// </summary>
        [HttpGet("prestamos")]
        public async Task<IActionResult> ListarPrestamos([FromQuery] bool soloActivos = false)
        {
            var prestamos = soloActivos
                ? await _prestamoRepo.ObtenerActivosAsync()
                : await _prestamoRepo.ObtenerTodosAsync();

            return Ok(prestamos.Select(MapearPrestamoResumen));
        }

        /// <summary>
        /// Registra la devolución de un libro.
        /// </summary>
        [HttpPost("prestamos/devolver")]
        public async Task<IActionResult> DevolverLibro([FromBody] DevolverLibroDTO request)
        {
            var prestamo = await _prestamoRepo.ObtenerPorIdAsync(request.PrestamoId);
            if (prestamo == null)
                return NotFound(new { mensaje = "Préstamo no encontrado." });

            if (prestamo.Estado != EstadoPrestamo.Activo)
                return BadRequest(new { mensaje = "Este préstamo ya fue cerrado." });

            prestamo.Estado = EstadoPrestamo.Devuelto;
            prestamo.FechaDevolucionReal = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(request.Observaciones))
                prestamo.Observaciones = request.Observaciones;

            await _prestamoRepo.ActualizarAsync(prestamo);

            // Incrementar disponibilidad del libro
            var libro = await _libroRepo.ObtenerPorIdAsync(prestamo.LibroId);
            if (libro != null)
            {
                libro.CantidadDisponible++;
                await _libroRepo.ActualizarAsync(libro);
            }

            return Ok(new { mensaje = "Devolución registrada exitosamente.", prestamoId = prestamo.Id });
        }

        // ── GESTIÓN DE LIBROS ──────────────────────────────────────────────

        /// <summary>
        /// Registra un nuevo libro en el inventario.
        /// </summary>
        [HttpPost("libros")]
        public async Task<IActionResult> RegistrarLibro([FromBody] CrearLibroDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (await _libroRepo.ObtenerPorISBNAsync(request.ISBN) != null)
                return Conflict(new { mensaje = "Ya existe un libro con ese ISBN." });

            var libro = new Libro
            {
                Titulo = request.Titulo,
                Autor = request.Autor,
                ISBN = request.ISBN,
                Editorial = request.Editorial,
                AnioPublicacion = request.AnioPublicacion,
                Categoria = request.Categoria,
                CantidadTotal = request.CantidadTotal,
                CantidadDisponible = request.CantidadTotal,
                ContenidoQR = _qrService.ContenidoQrLibro(0) // Se actualiza tras guardar
            };

            libro = await _libroRepo.CrearAsync(libro);
            libro.ContenidoQR = _qrService.ContenidoQrLibro(libro.Id);
            await _libroRepo.ActualizarAsync(libro);

            return CreatedAtAction(nameof(ObtenerLibro), new { id = libro.Id },
                MapearLibroResumen(libro));
        }

        /// <summary>
        /// Obtiene un libro por ID.
        /// </summary>
        [HttpGet("libros/{id}")]
        public async Task<IActionResult> ObtenerLibro(int id)
        {
            var libro = await _libroRepo.ObtenerPorIdAsync(id);
            if (libro == null) return NotFound();
            return Ok(MapearLibroResumen(libro));
        }

        /// <summary>
        /// Lista o busca libros del inventario.
        /// </summary>
        [HttpGet("libros")]
        public async Task<IActionResult> ListarLibros([FromQuery] string? buscar = null)
        {
            var libros = string.IsNullOrWhiteSpace(buscar)
                ? await _libroRepo.ObtenerTodosAsync()
                : await _libroRepo.BuscarAsync(buscar);

            return Ok(libros.Select(MapearLibroResumen));
        }

        // ── MÉTODOS AUXILIARES ─────────────────────────────────────────────

        private static PrestamoResumenDTO MapearPrestamoResumen(Prestamo p) => new()
        {
            Id = p.Id,
            NombreEstudiante = p.Usuario != null ? $"{p.Usuario.Nombre} {p.Usuario.Apellido}" : "N/A",
            CorreoEstudiante = p.Usuario?.CorreoInstitucional ?? "N/A",
            GradoEstudiante = p.Usuario?.Grado,
            TituloLibro = p.Libro?.Titulo ?? "N/A",
            AutorLibro = p.Libro?.Autor ?? "N/A",
            FechaPrestamo = p.FechaPrestamo,
            FechaDevolucionEsperada = p.FechaDevolucionEsperada,
            FechaDevolucionReal = p.FechaDevolucionReal,
            Estado = p.Estado.ToString(),
            ContenidoQR = p.ContenidoQR
        };

        private static LibroResumenDTO MapearLibroResumen(Libro l) => new()
        {
            Id = l.Id,
            Titulo = l.Titulo,
            Autor = l.Autor,
            ISBN = l.ISBN,
            Categoria = l.Categoria,
            CantidadDisponible = l.CantidadDisponible,
            CantidadTotal = l.CantidadTotal,
            ContenidoQR = l.ContenidoQR
        };
    }
}
