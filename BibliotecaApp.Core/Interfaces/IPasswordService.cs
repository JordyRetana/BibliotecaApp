namespace BibliotecaApp.Core.Interfaces
{
    /// <summary>
    /// Servicio de hashing y verificación de contraseñas usando BCrypt.
    /// </summary>
    public interface IPasswordService
    {
        string HashPassword(string plainPassword);
        bool VerifyPassword(string plainPassword, string hashedPassword);
        string GenerarContrasenaTemporalAleatoria();
    }
}
