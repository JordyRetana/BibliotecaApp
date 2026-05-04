using System.Collections.Generic;
using System.Threading.Tasks;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Core.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> ObtenerPorIdAsync(int id);
        Task<Usuario?> ObtenerPorCorreoAsync(string correo);
        Task<IEnumerable<Usuario>> ObtenerTodosAsync();
        Task<IEnumerable<Usuario>> ObtenerPorGradoAsync(string grado);
        Task<IEnumerable<Usuario>> ObtenerEstudiantesConPrestamosActivosAsync();
        Task<Usuario> CrearAsync(Usuario usuario);
        Task<Usuario> ActualizarAsync(Usuario usuario);
        Task EliminarAsync(int id);
        Task<bool> ExisteCorreoAsync(string correo);
        Task<IEnumerable<Usuario>> ObtenerNoSincronizadosAsync();
    }
}
