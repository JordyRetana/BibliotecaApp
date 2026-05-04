using System.Security.Claims;
using System.Threading.Tasks;
using BibliotecaApp.Core.DTOs;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaApp.Web.Controllers
{
    /// <summary>
    /// Controlador de autenticación: login, cambio de contraseña.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepo;
        private readonly IPasswordService _passwordService;
        private readonly JwtService _jwtService;

        public AuthController(
            IUsuarioRepository usuarioRepo,
            IPasswordService passwordService,
            JwtService jwtService)
        {
            _usuarioRepo = usuarioRepo;
            _passwordService = passwordService;
            _jwtService = jwtService;
        }

        /// <summary>
        /// Autentica un usuario y devuelve un token JWT.
        /// Si la contraseña es temporal, el campo ContrasenaEsTemporal será true.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var usuario = await _usuarioRepo.ObtenerPorCorreoAsync(request.Correo);
            if (usuario == null || !usuario.Activo)
                return Unauthorized(new { mensaje = "Credenciales inválidas." });

            if (!_passwordService.VerifyPassword(request.Contrasena, usuario.PasswordHash))
                return Unauthorized(new { mensaje = "Credenciales inválidas." });

            var token = _jwtService.GenerarToken(usuario);

            return Ok(new LoginResponseDTO
            {
                Token = token,
                Correo = usuario.CorreoInstitucional,
                NombreCompleto = $"{usuario.Nombre} {usuario.Apellido}",
                Rol = usuario.Rol.ToString(),
                ContrasenaEsTemporal = usuario.ContrasenaEsTemporal
            });
        }

        /// <summary>
        /// Permite al usuario autenticado cambiar su contraseña.
        /// Si la contraseña era temporal, se marca como definitiva.
        /// </summary>
        [HttpPost("cambiar-contrasena")]
        [Authorize]
        public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaDTO request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var usuarioIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(usuarioIdStr, out var usuarioId))
                return Unauthorized();

            var usuario = await _usuarioRepo.ObtenerPorIdAsync(usuarioId);
            if (usuario == null)
                return NotFound(new { mensaje = "Usuario no encontrado." });

            if (!_passwordService.VerifyPassword(request.ContrasenaActual, usuario.PasswordHash))
                return BadRequest(new { mensaje = "La contraseña actual es incorrecta." });

            usuario.PasswordHash = _passwordService.HashPassword(request.NuevaContrasena);
            usuario.ContrasenaEsTemporal = false;
            await _usuarioRepo.ActualizarAsync(usuario);

            return Ok(new { mensaje = "Contraseña actualizada exitosamente." });
        }

        /// <summary>
        /// Devuelve el perfil del usuario autenticado.
        /// </summary>
        [HttpGet("perfil")]
        [Authorize]
        public async Task<IActionResult> ObtenerPerfil()
        {
            var usuarioIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(usuarioIdStr, out var usuarioId))
                return Unauthorized();

            var usuario = await _usuarioRepo.ObtenerPorIdAsync(usuarioId);
            if (usuario == null)
                return NotFound();

            return Ok(new UsuarioResumenDTO
            {
                Id = usuario.Id,
                NombreCompleto = $"{usuario.Nombre} {usuario.Apellido}",
                CorreoInstitucional = usuario.CorreoInstitucional,
                Rol = usuario.Rol.ToString(),
                Grado = usuario.Grado,
                ContrasenaEsTemporal = usuario.ContrasenaEsTemporal
            });
        }
    }
}
