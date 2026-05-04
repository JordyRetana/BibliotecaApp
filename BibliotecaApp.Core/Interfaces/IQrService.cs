namespace BibliotecaApp.Core.Interfaces
{
    /// <summary>
    /// Servicio para generación dinámica de códigos QR.
    /// No almacena imágenes; genera el PNG en memoria bajo demanda.
    /// </summary>
    public interface IQrService
    {
        /// <summary>
        /// Genera un código QR como arreglo de bytes PNG a partir del contenido proporcionado.
        /// </summary>
        byte[] GenerarQrPng(string contenido);

        /// <summary>
        /// Genera un código QR como cadena Base64 para uso en HTML/API.
        /// </summary>
        string GenerarQrBase64(string contenido);

        /// <summary>
        /// Construye el contenido estándar del QR para un libro.
        /// </summary>
        string ContenidoQrLibro(int libroId);

        /// <summary>
        /// Construye el contenido estándar del QR para un préstamo.
        /// </summary>
        string ContenidoQrPrestamo(int prestamoId);

        /// <summary>
        /// Construye el contenido estándar del QR para un usuario.
        /// </summary>
        string ContenidoQrUsuario(int usuarioId);
    }
}
