using System;

namespace BibliotecaApp.Core.Models
{
    /// <summary>
    /// Representa un préstamo (ticket de retiro) de un libro a un estudiante.
    /// </summary>
    public class Prestamo
    {
        public int Id { get; set; }

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        public int LibroId { get; set; }
        public Libro? Libro { get; set; }

        public DateTime FechaPrestamo { get; set; } = DateTime.UtcNow;
        public DateTime? FechaDevolucionEsperada { get; set; }
        public DateTime? FechaDevolucionReal { get; set; }

        public EstadoPrestamo Estado { get; set; } = EstadoPrestamo.Activo;

        /// <summary>
        /// Observaciones adicionales del bibliotecario.
        /// </summary>
        public string? Observaciones { get; set; }

        /// <summary>
        /// Contenido del código QR del ticket de préstamo (ej: "PRESTAMO|ID:45").
        /// </summary>
        public string ContenidoQR { get; set; } = string.Empty;

        // Sincronización
        public bool SincronizadoEnNube { get; set; } = false;
        public DateTime? UltimaSincronizacion { get; set; }
        public bool EliminadoLogico { get; set; } = false;
    }

    public enum EstadoPrestamo
    {
        Activo = 1,
        Devuelto = 2,
        Vencido = 3
    }
}
