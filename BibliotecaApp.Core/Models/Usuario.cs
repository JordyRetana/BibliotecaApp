using System;
using System.Collections.Generic;

namespace BibliotecaApp.Core.Models
{
    /// <summary>
    /// Representa un usuario del sistema (Administrador o Estudiante).
    /// </summary>
    public class Usuario
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string CorreoInstitucional { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public RolUsuario Rol { get; set; }

        /// <summary>
        /// Grado del estudiante (ej: "Séptimo A", "Octavo B"). Nulo para administradores.
        /// </summary>
        public string? Grado { get; set; }

        /// <summary>
        /// Indica si la contraseña actual es temporal y debe ser cambiada.
        /// </summary>
        public bool ContrasenaEsTemporal { get; set; } = false;

        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime? FechaModificacion { get; set; }

        // Sincronización
        public bool SincronizadoEnNube { get; set; } = false;
        public DateTime? UltimaSincronizacion { get; set; }
        public bool EliminadoLogico { get; set; } = false;

        // Navegación
        public ICollection<Prestamo> Prestamos { get; set; } = new List<Prestamo>();
    }

    public enum RolUsuario
    {
        Administrador = 1,
        Estudiante = 2
    }
}
