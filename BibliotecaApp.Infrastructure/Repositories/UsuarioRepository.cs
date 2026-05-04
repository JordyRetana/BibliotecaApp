using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BibliotecaApp.Core.Interfaces;
using BibliotecaApp.Core.Models;
using BibliotecaApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaApp.Infrastructure.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly ApplicationDbContext _context;

        public UsuarioRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Usuario?> ObtenerPorIdAsync(int id)
            => await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == id);

        public async Task<Usuario?> ObtenerPorCorreoAsync(string correo)
            => await _context.Usuarios.FirstOrDefaultAsync(u => u.CorreoInstitucional == correo.ToLower().Trim());

        public async Task<IEnumerable<Usuario>> ObtenerTodosAsync()
            => await _context.Usuarios.OrderBy(u => u.Apellido).ThenBy(u => u.Nombre).ToListAsync();

        public async Task<IEnumerable<Usuario>> ObtenerPorGradoAsync(string grado)
            => await _context.Usuarios
                .Where(u => u.Rol == RolUsuario.Estudiante && u.Grado == grado)
                .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre)
                .ToListAsync();

        public async Task<IEnumerable<Usuario>> ObtenerEstudiantesConPrestamosActivosAsync()
            => await _context.Usuarios
                .Where(u => u.Rol == RolUsuario.Estudiante &&
                            u.Prestamos.Any(p => p.Estado == EstadoPrestamo.Activo))
                .Include(u => u.Prestamos.Where(p => p.Estado == EstadoPrestamo.Activo))
                    .ThenInclude(p => p.Libro)
                .OrderBy(u => u.Apellido)
                .ToListAsync();

        public async Task<Usuario> CrearAsync(Usuario usuario)
        {
            usuario.CorreoInstitucional = usuario.CorreoInstitucional.ToLower().Trim();
            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
            return usuario;
        }

        public async Task<Usuario> ActualizarAsync(Usuario usuario)
        {
            usuario.FechaModificacion = System.DateTime.UtcNow;
            usuario.SincronizadoEnNube = false;
            _context.Usuarios.Update(usuario);
            await _context.SaveChangesAsync();
            return usuario;
        }

        public async Task EliminarAsync(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario != null)
            {
                usuario.EliminadoLogico = true;
                usuario.SincronizadoEnNube = false;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExisteCorreoAsync(string correo)
            => await _context.Usuarios.AnyAsync(u => u.CorreoInstitucional == correo.ToLower().Trim());

        public async Task<IEnumerable<Usuario>> ObtenerNoSincronizadosAsync()
            => await _context.Usuarios.IgnoreQueryFilters()
                .Where(u => !u.SincronizadoEnNube)
                .ToListAsync();
    }
}
