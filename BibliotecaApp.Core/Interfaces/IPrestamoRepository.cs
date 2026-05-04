using System.Collections.Generic;
using System.Threading.Tasks;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Core.Interfaces
{
    public interface IPrestamoRepository
    {
        Task<Prestamo?> ObtenerPorIdAsync(int id);
        Task<IEnumerable<Prestamo>> ObtenerTodosAsync();
        Task<IEnumerable<Prestamo>> ObtenerActivosAsync();
        Task<IEnumerable<Prestamo>> ObtenerPorUsuarioAsync(int usuarioId);
        Task<IEnumerable<Prestamo>> ObtenerActivosPorUsuarioAsync(int usuarioId);
        Task<Prestamo> CrearAsync(Prestamo prestamo);
        Task<Prestamo> ActualizarAsync(Prestamo prestamo);
        Task<IEnumerable<Prestamo>> ObtenerNoSincronizadosAsync();
    }
}
