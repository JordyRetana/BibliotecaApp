using System;
using BibliotecaApp.Core.Interfaces;
using QRCoder;

namespace BibliotecaApp.Infrastructure.Services
{
    /// <summary>
    /// Implementación de IQrService usando la librería QRCoder.
    /// Los códigos QR se generan dinámicamente en memoria; no se almacenan imágenes en la base de datos.
    /// El contenido del QR sigue el formato: "ENTIDAD|ID:n" (ej: "LIBRO|ID:42").
    /// </summary>
    public class QrService : IQrService
    {
        private const int PixelsPerModule = 10;

        public byte[] GenerarQrPng(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido))
                throw new ArgumentException("El contenido del QR no puede estar vacío.", nameof(contenido));

            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.M);
            using var qrCode = new PngByteQRCode(qrData);
            return qrCode.GetGraphic(PixelsPerModule);
        }

        public string GenerarQrBase64(string contenido)
        {
            var pngBytes = GenerarQrPng(contenido);
            return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
        }

        public string ContenidoQrLibro(int libroId)
            => $"LIBRO|ID:{libroId}";

        public string ContenidoQrPrestamo(int prestamoId)
            => $"PRESTAMO|ID:{prestamoId}";

        public string ContenidoQrUsuario(int usuarioId)
            => $"USUARIO|ID:{usuarioId}";
    }
}
