using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BibliotecaApp.Core.DTOs;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaApp.Web.Controllers
{
    /// <summary>
    /// Portal del estudiante: consulta de préstamos activos e historial.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Estudiante")]
    public class EstudianteController : ControllerBase
    {
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IUsuarioRepository _usuarioRepo;

        public EstudianteController(
            IPrestamoRepository prestamoRepo,
            IUsuarioRepository usuarioRepo)
        {
            _prestamoRepo = prestamoRepo;
            _usuarioRepo = usuarioRepo;
        }

        /// <summary>
        /// Devuelve los préstamos activos del estudiante autenticado.
        /// </summary>
        [HttpGet("mis-prestamos/activos")]
        public async Task<IActionResult> MisPrestamosActivos()
        {
            var usuarioId = ObtenerUsuarioId();
            if (usuarioId == null) return Unauthorized();

            // Verificar que la contraseña no sea temporal
            var usuario = await _usuarioRepo.ObtenerPorIdAsync(usuarioId.Value);
            if (usuario?.ContrasenaEsTemporal == true)
                return StatusCode(403, new
                {
                    mensaje = "Debe cambiar su contraseña temporal antes de acceder al sistema.",
                    requiereCambioContrasena = true
                });

            var prestamos = await _prestamoRepo.ObtenerActivosPorUsuarioAsync(usuarioId.Value);
            return Ok(prestamos.Select(MapearPrestamo));
        }

        /// <summary>
        /// Devuelve el historial completo de préstamos del estudiante autenticado.
        /// </summary>
        [HttpGet("mis-prestamos/historial")]
        public async Task<IActionResult> MiHistorial()
        {
            var usuarioId = ObtenerUsuarioId();
            if (usuarioId == null) return Unauthorized();

            var usuario = await _usuarioRepo.ObtenerPorIdAsync(usuarioId.Value);
            if (usuario?.ContrasenaEsTemporal == true)
                return StatusCode(403, new
                {
                    mensaje = "Debe cambiar su contraseña temporal antes de acceder al sistema.",
                    requiereCambioContrasena = true
                });

            var prestamos = await _prestamoRepo.ObtenerPorUsuarioAsync(usuarioId.Value);
            return Ok(prestamos.Select(MapearPrestamo));
        }

        // ── AUXILIARES ────────────────────────────────────────────────────

        private int? ObtenerUsuarioId()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idStr, out var id) ? id : null;
        }

        private static object MapearPrestamo(Prestamo p) => new
        {
            p.Id,
            TituloLibro = p.Libro?.Titulo ?? "N/A",
            AutorLibro = p.Libro?.Autor ?? "N/A",
            ISBN = p.Libro?.ISBN ?? "N/A",
            p.FechaPrestamo,
            p.FechaDevolucionEsperada,
            p.FechaDevolucionReal,
            Estado = p.Estado.ToString(),
            p.ContenidoQR
        };
    }
}
