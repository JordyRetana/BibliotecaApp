using System;
using BibliotecaApp.Core.Interfaces;
using BC = BCrypt.Net.BCrypt;

namespace BibliotecaApp.Infrastructure.Services
{
    /// <summary>
    /// Implementación de IPasswordService usando BCrypt para hashing seguro de contraseñas.
    /// </summary>
    public class PasswordService : IPasswordService
    {
        private const int WorkFactor = 12;

        public string HashPassword(string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword))
                throw new ArgumentException("La contraseña no puede estar vacía.", nameof(plainPassword));

            return BC.HashPassword(plainPassword, WorkFactor);
        }

        public bool VerifyPassword(string plainPassword, string hashedPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword) || string.IsNullOrWhiteSpace(hashedPassword))
                return false;

            return BC.Verify(plainPassword, hashedPassword);
        }

        public string GenerarContrasenaTemporalAleatoria()
        {
            // Genera una contraseña temporal de 10 caracteres alfanuméricos
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";
            var random = new Random();
            var resultado = new char[10];
            for (int i = 0; i < resultado.Length; i++)
                resultado[i] = chars[random.Next(chars.Length)];
            return new string(resultado);
        }
    }
}
