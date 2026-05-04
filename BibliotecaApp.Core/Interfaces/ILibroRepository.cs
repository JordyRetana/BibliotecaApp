using System.Collections.Generic;
using System.Threading.Tasks;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Core.Interfaces
{
    public interface ILibroRepository
    {
        Task<Libro?> ObtenerPorIdAsync(int id);
        Task<Libro?> ObtenerPorISBNAsync(string isbn);
        Task<IEnumerable<Libro>> ObtenerTodosAsync();
        Task<IEnumerable<Libro>> BuscarAsync(string termino);
        Task<Libro> CrearAsync(Libro libro);
        Task<Libro> ActualizarAsync(Libro libro);
        Task EliminarAsync(int id);
        Task<IEnumerable<Libro>> ObtenerNoSincronizadosAsync();
    }
}
