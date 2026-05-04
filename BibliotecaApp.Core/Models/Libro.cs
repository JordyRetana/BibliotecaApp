using System;
using System.Collections.Generic;

namespace BibliotecaApp.Core.Models
{
    /// <summary>
    /// Representa un libro del inventario de la biblioteca.
    /// </summary>
    public class Libro
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string? Editorial { get; set; }
        public int? AnioPublicacion { get; set; }
        public string? Categoria { get; set; }
        public int CantidadTotal { get; set; } = 1;
        public int CantidadDisponible { get; set; } = 1;
        public bool Activo { get; set; } = true;

        /// <summary>
        /// Contenido del código QR (ej: "LIBRO|ID:123"). Se genera dinámicamente; no se almacena imagen.
        /// </summary>
        public string ContenidoQR { get; set; } = string.Empty;

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
        public DateTime? FechaModificacion { get; set; }

        // Sincronización
        public bool SincronizadoEnNube { get; set; } = false;
        public DateTime? UltimaSincronizacion { get; set; }
        public bool EliminadoLogico { get; set; } = false;

        // Navegación
        public ICollection<Prestamo> Prestamos { get; set; } = new List<Prestamo>();
    }
}
