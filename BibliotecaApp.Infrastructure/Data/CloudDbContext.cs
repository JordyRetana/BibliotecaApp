using Microsoft.EntityFrameworkCore;
using BibliotecaApp.Core.Models;

namespace BibliotecaApp.Infrastructure.Data
{
    /// <summary>
    /// Contexto de Entity Framework Core para la base de datos en la nube (Supabase/PostgreSQL).
    /// Comparte el mismo esquema que ApplicationDbContext para garantizar compatibilidad total.
    /// </summary>
    public class CloudDbContext : DbContext
    {
        public CloudDbContext(DbContextOptions<CloudDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Libro> Libros { get; set; }
        public DbSet<Prestamo> Prestamos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // El esquema es idéntico al de ApplicationDbContext.
            // Se reutiliza la misma configuración de tablas y columnas.

            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.ToTable("usuarios");
                entity.HasKey(u => u.Id);
                entity.Property(u => u.Id).HasColumnName("id").UseIdentityColumn();
                entity.Property(u => u.Nombre).HasColumnName("nombre").IsRequired().HasMaxLength(100);
                entity.Property(u => u.Apellido).HasColumnName("apellido").IsRequired().HasMaxLength(100);
                entity.Property(u => u.CorreoInstitucional).HasColumnName("correo_institucional").IsRequired().HasMaxLength(200);
                entity.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
                entity.Property(u => u.Rol).HasColumnName("rol").HasConversion<int>();
                entity.Property(u => u.Grado).HasColumnName("grado").HasMaxLength(50);
                entity.Property(u => u.ContrasenaEsTemporal).HasColumnName("contrasena_es_temporal").HasDefaultValue(false);
                entity.Property(u => u.Activo).HasColumnName("activo").HasDefaultValue(true);
                entity.Property(u => u.FechaCreacion).HasColumnName("fecha_creacion");
                entity.Property(u => u.FechaModificacion).HasColumnName("fecha_modificacion");
                entity.Property(u => u.SincronizadoEnNube).HasColumnName("sincronizado_en_nube").HasDefaultValue(false);
                entity.Property(u => u.UltimaSincronizacion).HasColumnName("ultima_sincronizacion");
                entity.Property(u => u.EliminadoLogico).HasColumnName("eliminado_logico").HasDefaultValue(false);
                entity.HasIndex(u => u.CorreoInstitucional).IsUnique();
                entity.HasQueryFilter(u => !u.EliminadoLogico);
            });

            modelBuilder.Entity<Libro>(entity =>
            {
                entity.ToTable("libros");
                entity.HasKey(l => l.Id);
                entity.Property(l => l.Id).HasColumnName("id").UseIdentityColumn();
                entity.Property(l => l.Titulo).HasColumnName("titulo").IsRequired().HasMaxLength(300);
                entity.Property(l => l.Autor).HasColumnName("autor").IsRequired().HasMaxLength(200);
                entity.Property(l => l.ISBN).HasColumnName("isbn").IsRequired().HasMaxLength(20);
                entity.Property(l => l.Editorial).HasColumnName("editorial").HasMaxLength(200);
                entity.Property(l => l.AnioPublicacion).HasColumnName("anio_publicacion");
                entity.Property(l => l.Categoria).HasColumnName("categoria").HasMaxLength(100);
                entity.Property(l => l.CantidadTotal).HasColumnName("cantidad_total").HasDefaultValue(1);
                entity.Property(l => l.CantidadDisponible).HasColumnName("cantidad_disponible").HasDefaultValue(1);
                entity.Property(l => l.Activo).HasColumnName("activo").HasDefaultValue(true);
                entity.Property(l => l.ContenidoQR).HasColumnName("contenido_qr").IsRequired().HasMaxLength(100);
                entity.Property(l => l.FechaRegistro).HasColumnName("fecha_registro");
                entity.Property(l => l.FechaModificacion).HasColumnName("fecha_modificacion");
                entity.Property(l => l.SincronizadoEnNube).HasColumnName("sincronizado_en_nube").HasDefaultValue(false);
                entity.Property(l => l.UltimaSincronizacion).HasColumnName("ultima_sincronizacion");
                entity.Property(l => l.EliminadoLogico).HasColumnName("eliminado_logico").HasDefaultValue(false);
                entity.HasIndex(l => l.ISBN).IsUnique();
                entity.HasQueryFilter(l => !l.EliminadoLogico);
            });

            modelBuilder.Entity<Prestamo>(entity =>
            {
                entity.ToTable("prestamos");
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Id).HasColumnName("id").UseIdentityColumn();
                entity.Property(p => p.UsuarioId).HasColumnName("usuario_id");
                entity.Property(p => p.LibroId).HasColumnName("libro_id");
                entity.Property(p => p.FechaPrestamo).HasColumnName("fecha_prestamo");
                entity.Property(p => p.FechaDevolucionEsperada).HasColumnName("fecha_devolucion_esperada");
                entity.Property(p => p.FechaDevolucionReal).HasColumnName("fecha_devolucion_real");
                entity.Property(p => p.Estado).HasColumnName("estado").HasConversion<int>();
                entity.Property(p => p.Observaciones).HasColumnName("observaciones").HasMaxLength(500);
                entity.Property(p => p.ContenidoQR).HasColumnName("contenido_qr").IsRequired().HasMaxLength(100);
                entity.Property(p => p.SincronizadoEnNube).HasColumnName("sincronizado_en_nube").HasDefaultValue(false);
                entity.Property(p => p.UltimaSincronizacion).HasColumnName("ultima_sincronizacion");
                entity.Property(p => p.EliminadoLogico).HasColumnName("eliminado_logico").HasDefaultValue(false);

                entity.HasOne(p => p.Usuario)
                      .WithMany(u => u.Prestamos)
                      .HasForeignKey(p => p.UsuarioId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Libro)
                      .WithMany(l => l.Prestamos)
                      .HasForeignKey(p => p.LibroId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasQueryFilter(p => !p.EliminadoLogico);
            });
        }
    }
}
