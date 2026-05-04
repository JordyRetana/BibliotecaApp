using BibliotecaApp.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaApp.Web.Controllers
{
    /// <summary>
    /// Endpoint para generación dinámica de imágenes QR.
    /// Los QR se generan en tiempo real a partir del contenido almacenado en la base de datos.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class QrController : ControllerBase
    {
        private readonly IQrService _qrService;
        private readonly ILibroRepository _libroRepo;
        private readonly IPrestamoRepository _prestamoRepo;
        private readonly IUsuarioRepository _usuarioRepo;

        public QrController(
            IQrService qrService,
            ILibroRepository libroRepo,
            IPrestamoRepository prestamoRepo,
            IUsuarioRepository usuarioRepo)
        {
            _qrService = qrService;
            _libroRepo = libroRepo;
            _prestamoRepo = prestamoRepo;
            _usuarioRepo = usuarioRepo;
        }

        /// <summary>
        /// Genera y devuelve la imagen PNG del código QR de un libro.
        /// </summary>
        [HttpGet("libro/{id}")]
        public async Task<IActionResult> QrLibro(int id)
        {
            var libro = await _libroRepo.ObtenerPorIdAsync(id);
            if (libro == null) return NotFound();

            var pngBytes = _qrService.GenerarQrPng(libro.ContenidoQR);
            return File(pngBytes, "image/png", $"qr-libro-{id}.png");
        }

        /// <summary>
        /// Genera y devuelve la imagen PNG del código QR de un préstamo (ticket).
        /// </summary>
        [HttpGet("prestamo/{id}")]
        public async Task<IActionResult> QrPrestamo(int id)
        {
            var prestamo = await _prestamoRepo.ObtenerPorIdAsync(id);
            if (prestamo == null) return NotFound();

            var pngBytes = _qrService.GenerarQrPng(prestamo.ContenidoQR);
            return File(pngBytes, "image/png", $"qr-prestamo-{id}.png");
        }

        /// <summary>
        /// Genera y devuelve la imagen PNG del código QR de un usuario.
        /// Solo accesible por administradores.
        /// </summary>
        [HttpGet("usuario/{id}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> QrUsuario(int id)
        {
            var usuario = await _usuarioRepo.ObtenerPorIdAsync(id);
            if (usuario == null) return NotFound();

            var contenido = _qrService.ContenidoQrUsuario(usuario.Id);
            var pngBytes = _qrService.GenerarQrPng(contenido);
            return File(pngBytes, "image/png", $"qr-usuario-{id}.png");
        }

        /// <summary>
        /// Genera un QR a partir de contenido arbitrario (uso interno/testing).
        /// Solo accesible por administradores.
        /// </summary>
        [HttpGet("generar")]
        [Authorize(Roles = "Administrador")]
        public IActionResult GenerarQrPersonalizado([FromQuery] string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido))
                return BadRequest(new { mensaje = "El contenido no puede estar vacío." });

            var pngBytes = _qrService.GenerarQrPng(contenido);
            return File(pngBytes, "image/png", "qr-personalizado.png");
        }
    }
}
