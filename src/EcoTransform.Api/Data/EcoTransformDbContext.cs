using EcoTransform.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Data;

/// <summary>
/// Conecta las entidades del programa con las tablas de la base EcoTransformDB_Diseno.
/// La base ya existe: sus cambios se hacen con scripts SQL, no con migraciones.
/// </summary>
public class EcoTransformDbContext : DbContext
{
    public EcoTransformDbContext(DbContextOptions<EcoTransformDbContext> options)
        : base(options)
    {
    }

    // Tabla de proveedores de material reciclable.
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();

    // Catálogo de tipos de material (plástico, caucho y orgánicos).
    public DbSet<TipoMaterial> TiposMaterial => Set<TipoMaterial>();

    // Lotes de material recibidos de los proveedores.
    public DbSet<Lote> Lotes => Set<Lote>();

    // Productos que se pueden fabricar con material reciclado.
    public DbSet<Producto> Productos => Set<Producto>();

    // Usuarios del sistema (login y roles).
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    // Códigos temporales para recuperar la contraseña.
    public DbSet<TokenRecuperacion> TokensRecuperacion => Set<TokenRecuperacion>();

    // Inventario de materiales (módulo 04).
    public DbSet<Almacen> Almacenes => Set<Almacen>();
    public DbSet<TipoMovimiento> TiposMovimiento => Set<TipoMovimiento>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<ExistenciaLote> ExistenciasLote => Set<ExistenciaLote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Proveedores.
        modelBuilder.Entity<Proveedor>(entidad =>
        {
            entidad.ToTable("Proveedores", "abastecimiento");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entidad.Property(p => p.Identificacion).IsRequired().HasMaxLength(20);
            entidad.Property(p => p.Telefono).HasMaxLength(20);
            entidad.Property(p => p.Correo).HasMaxLength(150);
            entidad.Property(p => p.Direccion).HasMaxLength(250);
        });

        // Tipos de material.
        modelBuilder.Entity<TipoMaterial>(entidad =>
        {
            entidad.ToTable("TiposMaterial", "catalogo");
            entidad.HasKey(t => t.Id);
            entidad.Property(t => t.Nombre).IsRequired().HasMaxLength(100);
            entidad.Property(t => t.Descripcion).HasMaxLength(300);
            entidad.Property(t => t.PurezaMinima).HasPrecision(5, 2);
            entidad.Property(t => t.ContaminacionMaxima).HasPrecision(5, 2);

            // La ruta (enum) corresponde al Id de catalogo.RutasProceso.
            entidad.Property(t => t.Ruta).HasColumnName("RutaProcesoId").HasConversion<int>();
        });

        // Lotes.
        modelBuilder.Entity<Lote>(entidad =>
        {
            entidad.ToTable("Lotes", "abastecimiento");
            entidad.HasKey(l => l.Id);
            entidad.Property(l => l.Codigo).IsRequired().HasMaxLength(20);
            entidad.Property(l => l.PesoKg).HasPrecision(10, 2);
            entidad.Property(l => l.PurezaMedida).HasPrecision(5, 2);
            entidad.Property(l => l.ContaminacionMedida).HasPrecision(5, 2);
            entidad.Property(l => l.Observaciones).HasMaxLength(1000);
            entidad.Property(l => l.Activo).HasDefaultValue(true);

            // El estado se guarda como tinyint.
            entidad.Property(l => l.Estado).HasConversion<byte>();

            // Cada lote pertenece a un proveedor.
            entidad.HasOne(l => l.Proveedor)
                .WithMany()
                .HasForeignKey(l => l.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cada lote es de un tipo de material del catálogo.
            entidad.HasOne(l => l.TipoMaterial)
                .WithMany()
                .HasForeignKey(l => l.TipoMaterialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Productos.
        modelBuilder.Entity<Producto>(entidad =>
        {
            entidad.ToTable("Productos", "produccion");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entidad.Property(p => p.Categoria).IsRequired().HasMaxLength(60);
            entidad.Property(p => p.Unidad).IsRequired().HasMaxLength(20);
            entidad.Property(p => p.PesoUnitarioKg).HasPrecision(10, 3);
            entidad.Property(p => p.Descripcion).HasMaxLength(500);

            // La ruta (enum) corresponde al Id de catalogo.RutasProceso.
            entidad.Property(p => p.Ruta).HasColumnName("RutaProcesoId").HasConversion<int>();
        });

        // Usuarios.
        modelBuilder.Entity<Usuario>(entidad =>
        {
            entidad.ToTable("Usuarios", "seguridad");
            entidad.HasKey(u => u.Id);
            entidad.Property(u => u.Nombre).IsRequired().HasMaxLength(100);
            entidad.Property(u => u.Correo).IsRequired().HasMaxLength(150);
            entidad.Property(u => u.ContrasenaHash).IsRequired().HasMaxLength(500);

            // El rol (enum) corresponde al Id de seguridad.Roles.
            entidad.Property(u => u.Rol).HasColumnName("RolId").HasConversion<int>();
        });

        // Códigos para recuperar la contraseña.
        modelBuilder.Entity<TokenRecuperacion>(entidad =>
        {
            entidad.ToTable("TokensRecuperacion", "seguridad");
            entidad.HasKey(t => t.Id);
            entidad.Property(t => t.CodigoHash).IsRequired().HasMaxLength(200);

            // En la base la columna se llama FechaExpiracion.
            entidad.Property(t => t.FechaExpira).HasColumnName("FechaExpiracion");

            entidad.HasOne(t => t.Usuario)
                .WithMany()
                .HasForeignKey(t => t.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Inventario (esquema inventario).
        modelBuilder.Entity<Almacen>().ToTable("Almacenes", "inventario");
        modelBuilder.Entity<TipoMovimiento>().ToTable("TiposMovimiento", "inventario");

        modelBuilder.Entity<MovimientoInventario>(entidad =>
        {
            entidad.ToTable("MovimientosInventario", "inventario");
            entidad.Property(m => m.CantidadKg).HasPrecision(10, 2);
        });

        modelBuilder.Entity<ExistenciaLote>(entidad =>
        {
            entidad.ToTable("ExistenciasLote", "inventario");
            entidad.Property(e => e.CantidadKg).HasPrecision(10, 2);
        });
    }
}