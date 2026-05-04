using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using BibliotecaApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaApp.Infrastructure.Repositories
{
    public class PrestamoRepository : IPrestamoRepository
    {
        private readonly ApplicationDbContext _context;

        public PrestamoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Prestamo?> ObtenerPorIdAsync(int id)
            => await _context.Prestamos
                .Include(p => p.Usuario)
                .Include(p => p.Libro)
                .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<IEnumerable<Prestamo>> ObtenerTodosAsync()
            => await _context.Prestamos
                .Include(p => p.Usuario)
                .Include(p => p.Libro)
                .OrderByDescending(p => p.FechaPrestamo)
                .ToListAsync();

        public async Task<IEnumerable<Prestamo>> ObtenerActivosAsync()
            => await _context.Prestamos
                .Include(p => p.Usuario)
                .Include(p => p.Libro)
                .Where(p => p.Estado == EstadoPrestamo.Activo)
                .OrderBy(p => p.FechaDevolucionEsperada)
                .ToListAsync();

        public async Task<IEnumerable<Prestamo>> ObtenerPorUsuarioAsync(int usuarioId)
            => await _context.Prestamos
                .Include(p => p.Libro)
                .Where(p => p.UsuarioId == usuarioId)
                .OrderByDescending(p => p.FechaPrestamo)
                .ToListAsync();

        public async Task<IEnumerable<Prestamo>> ObtenerActivosPorUsuarioAsync(int usuarioId)
            => await _context.Prestamos
                .Include(p => p.Libro)
                .Where(p => p.UsuarioId == usuarioId && p.Estado == EstadoPrestamo.Activo)
                .OrderBy(p => p.FechaDevolucionEsperada)
                .ToListAsync();

        public async Task<Prestamo> CrearAsync(Prestamo prestamo)
        {
            _context.Prestamos.Add(prestamo);
            await _context.SaveChangesAsync();
            return prestamo;
        }

        public async Task<Prestamo> ActualizarAsync(Prestamo prestamo)
        {
            prestamo.SincronizadoEnNube = false;
            _context.Prestamos.Update(prestamo);
            await _context.SaveChangesAsync();
            return prestamo;
        }

        public async Task<IEnumerable<Prestamo>> ObtenerNoSincronizadosAsync()
            => await _context.Prestamos.IgnoreQueryFilters()
                .Where(p => !p.SincronizadoEnNube)
                .ToListAsync();
    }
}
