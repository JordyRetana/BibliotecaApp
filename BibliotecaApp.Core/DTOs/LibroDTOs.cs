using System.ComponentModel.DataAnnotations;

namespace BibliotecaApp.Core.DTOs
{
    public class CrearLibroDTO
    {
        [Required]
        public string Titulo { get; set; } = string.Empty;

        [Required]
        public string Autor { get; set; } = string.Empty;

        [Required]
        public string ISBN { get; set; } = string.Empty;

        public string? Editorial { get; set; }
        public int? AnioPublicacion { get; set; }
        public string? Categoria { get; set; }

        [Range(1, int.MaxValue)]
        public int CantidadTotal { get; set; } = 1;
    }

    public class LibroResumenDTO
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public int CantidadDisponible { get; set; }
        public int CantidadTotal { get; set; }
        public string ContenidoQR { get; set; } = string.Empty;
    }
}
