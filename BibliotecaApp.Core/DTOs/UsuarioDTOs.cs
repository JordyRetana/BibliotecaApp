using System.ComponentModel.DataAnnotations;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Core.DTOs
{
    public class CrearEstudianteDTO
    {
        [Required]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Apellido { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string CorreoInstitucional { get; set; } = string.Empty;

        public string? Grado { get; set; }
    }

    public class UsuarioResumenDTO
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoInstitucional { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public string? Grado { get; set; }
        public bool ContrasenaEsTemporal { get; set; }
        public bool TienePrestamosActivos { get; set; }
    }
}
