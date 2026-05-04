using System;

namespace BibliotecaApp.Core.Models
{
    /// <summary>
    /// Registro de auditoría de cada operación de sincronización entre local y nube.
    /// </summary>
    public class RegistroSincronizacion
    {
        public int Id { get; set; }
        public DateTime FechaInicio { get; set; } = DateTime.UtcNow;
        public DateTime? FechaFin { get; set; }
        public bool Exitoso { get; set; }
        public string? MensajeError { get; set; }
        public int RegistrosSubidos { get; set; }
        public int RegistrosDescargados { get; set; }
        public DireccionSincronizacion Direccion { get; set; }
    }

    public enum DireccionSincronizacion
    {
        LocalANube = 1,
        NubeALocal = 2,
        Bidireccional = 3
    }
}
