using System;
using System.ComponentModel.DataAnnotations;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Core.DTOs
{
    public class CrearPrestamoDTO
    {
        [Required]
        public string CorreoEstudiante { get; set; } = string.Empty;

        [Required]
        public int LibroId { get; set; }

        public DateTime? FechaDevolucionEsperada { get; set; }
        public string? Observaciones { get; set; }

        // Si el estudiante no existe, se crea automáticamente con estos datos
        public string? NombreEstudiante { get; set; }
        public string? ApellidoEstudiante { get; set; }
        public string? GradoEstudiante { get; set; }
    }

    public class PrestamoResumenDTO
    {
        public int Id { get; set; }
        public string NombreEstudiante { get; set; } = string.Empty;
        public string CorreoEstudiante { get; set; } = string.Empty;
        public string? GradoEstudiante { get; set; }
        public string TituloLibro { get; set; } = string.Empty;
        public string AutorLibro { get; set; } = string.Empty;
        public DateTime FechaPrestamo { get; set; }
        public DateTime? FechaDevolucionEsperada { get; set; }
        public DateTime? FechaDevolucionReal { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string ContenidoQR { get; set; } = string.Empty;
    }

    public class DevolverLibroDTO
    {
        [Required]
        public int PrestamoId { get; set; }
        public string? Observaciones { get; set; }
    }
}
