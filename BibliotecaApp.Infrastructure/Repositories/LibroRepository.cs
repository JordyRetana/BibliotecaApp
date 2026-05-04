using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using BibliotecaApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaApp.Infrastructure.Repositories
{
    public class LibroRepository : ILibroRepository
    {
        private readonly ApplicationDbContext _context;

        public LibroRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Libro?> ObtenerPorIdAsync(int id)
            => await _context.Libros.FirstOrDefaultAsync(l => l.Id == id);

        public async Task<Libro?> ObtenerPorISBNAsync(string isbn)
            => await _context.Libros.FirstOrDefaultAsync(l => l.ISBN == isbn.Trim());

        public async Task<IEnumerable<Libro>> ObtenerTodosAsync()
            => await _context.Libros.OrderBy(l => l.Titulo).ToListAsync();

        public async Task<IEnumerable<Libro>> BuscarAsync(string termino)
        {
            var t = termino.ToLower().Trim();
            return await _context.Libros
                .Where(l => l.Titulo.ToLower().Contains(t) ||
                            l.Autor.ToLower().Contains(t) ||
                            l.ISBN.Contains(t) ||
                            (l.Categoria != null && l.Categoria.ToLower().Contains(t)))
                .OrderBy(l => l.Titulo)
                .ToListAsync();
        }

        public async Task<Libro> CrearAsync(Libro libro)
        {
            libro.ISBN = libro.ISBN.Trim();
            _context.Libros.Add(libro);
            await _context.SaveChangesAsync();
            return libro;
        }

        public async Task<Libro> ActualizarAsync(Libro libro)
        {
            libro.FechaModificacion = System.DateTime.UtcNow;
            libro.SincronizadoEnNube = false;
            _context.Libros.Update(libro);
            await _context.SaveChangesAsync();
            return libro;
        }

        public async Task EliminarAsync(int id)
        {
            var libro = await _context.Libros.FindAsync(id);
            if (libro != null)
            {
                libro.EliminadoLogico = true;
                libro.SincronizadoEnNube = false;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Libro>> ObtenerNoSincronizadosAsync()
            => await _context.Libros.IgnoreQueryFilters()
                .Where(l => !l.SincronizadoEnNube)
                .ToListAsync();
    }
}
