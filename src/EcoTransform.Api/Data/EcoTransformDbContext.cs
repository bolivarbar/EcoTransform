using EcoTransform.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Data;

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración de la tabla Proveedores.
        modelBuilder.Entity<Proveedor>(entidad =>
        {
            entidad.ToTable("Proveedores", "abastecimiento");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entidad.Property(p => p.Identificacion).IsRequired().HasMaxLength(20);
            entidad.Property(p => p.Telefono).HasMaxLength(20);
            entidad.Property(p => p.Correo).HasMaxLength(150);
            entidad.Property(p => p.Direccion).HasMaxLength(250);

            // No se permiten dos proveedores con la misma identificación.
            entidad.HasIndex(p => p.Identificacion).IsUnique();
        });

        // Configuración de la tabla TiposMaterial.
        modelBuilder.Entity<TipoMaterial>(entidad =>
        {
            entidad.ToTable("TiposMaterial", "catalogo");
            entidad.HasKey(t => t.Id);
            entidad.Property(t => t.Nombre).IsRequired().HasMaxLength(100);
            entidad.Property(t => t.Descripcion).HasMaxLength(250);
            entidad.Property(t => t.PurezaMinima).HasPrecision(5, 2);
            entidad.Property(t => t.ContaminacionMaxima).HasPrecision(5, 2);

            // No se permiten dos tipos de material con el mismo nombre.
            entidad.HasIndex(t => t.Nombre).IsUnique();

            // Datos iniciales: un tipo representativo por cada ruta de reciclaje.
            entidad.HasData(
                new TipoMaterial
                {
                    Id = 1,
                    Nombre = "PET (botellas de plástico)",
                    Ruta = RutaMaterial.Plastico,
                    Descripcion = "Plástico PET limpio, sin tapas ni etiquetas.",
                    PurezaMinima = 90m,
                    ContaminacionMaxima = 10m,
                    Activo = true
                },
                new TipoMaterial
                {
                    Id = 2,
                    Nombre = "Caucho de neumáticos usados",
                    Ruta = RutaMaterial.Caucho,
                    Descripcion = "Neumáticos fuera de uso, con acero y fibras por separar.",
                    PurezaMinima = 85m,
                    ContaminacionMaxima = 15m,
                    Activo = true
                },
                new TipoMaterial
                {
                    Id = 3,
                    Nombre = "Residuos orgánicos para compost",
                    Ruta = RutaMaterial.Organico,
                    Descripcion = "Restos de cocina y vegetales, sin plásticos ni vidrio.",
                    PurezaMinima = 95m,
                    ContaminacionMaxima = 5m,
                    Activo = true
                });
        });

        // Configuración de la tabla Lotes.
        modelBuilder.Entity<Lote>(entidad =>
        {
            entidad.ToTable("Lotes", "abastecimiento");
            entidad.HasKey(l => l.Id);
            entidad.Property(l => l.Codigo).IsRequired().HasMaxLength(30);
            entidad.Property(l => l.PesoKg).HasPrecision(10, 2);
            entidad.Property(l => l.PurezaMedida).HasPrecision(5, 2);
            entidad.Property(l => l.ContaminacionMedida).HasPrecision(5, 2);
            entidad.Property(l => l.Observaciones).HasMaxLength(500);
            entidad.Property(l => l.Activo).HasDefaultValue(true);

            // No se permiten dos lotes con el mismo código.
            entidad.HasIndex(l => l.Codigo).IsUnique();

            // Cada lote pertenece a un proveedor (no se puede borrar un proveedor con lotes).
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

        // Configuración de la tabla Productos.
        modelBuilder.Entity<Producto>(entidad =>
        {
            entidad.ToTable("Productos", "produccion");
            entidad.HasKey(p => p.Id);
            entidad.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            entidad.Property(p => p.Categoria).IsRequired().HasMaxLength(100);
            entidad.Property(p => p.Unidad).IsRequired().HasMaxLength(30);
            entidad.Property(p => p.PesoUnitarioKg).HasPrecision(10, 3);
            entidad.Property(p => p.Descripcion).HasMaxLength(250);

            // No se permiten dos productos con el mismo nombre.
            entidad.HasIndex(p => p.Nombre).IsUnique();

            // Datos iniciales: un producto de referencia por cada ruta de reciclaje.
            // Los pesos unitarios son valores referenciales (supuestos educativos).
            entidad.HasData(
                new Producto
                {
                    Id = 1,
                    Nombre = "Silla de plástico reciclado",
                    Ruta = RutaMaterial.Plastico,
                    Categoria = "Mobiliario",
                    Unidad = "unidad",
                    PesoUnitarioKg = 4.5m,
                    Descripcion = "Silla fabricada con plástico reciclado.",
                    Activo = true
                },
                new Producto
                {
                    Id = 2,
                    Nombre = "Baldosa de piso de caucho reciclado",
                    Ruta = RutaMaterial.Caucho,
                    Categoria = "Construcción",
                    Unidad = "unidad",
                    PesoUnitarioKg = 3.2m,
                    Descripcion = "Baldosa de piso con granulado de caucho de neumáticos.",
                    Activo = true
                },
                new Producto
                {
                    Id = 3,
                    Nombre = "Compost / abono orgánico",
                    Ruta = RutaMaterial.Organico,
                    Categoria = "Agricultura",
                    Unidad = "kg",
                    PesoUnitarioKg = 1m,
                    Descripcion = "Abono obtenido por compostaje de residuos orgánicos.",
                    Activo = true
                });
        });

        // Configuración de la tabla Usuarios.
        // El primer usuario administrador se crea desde la API (no se siembra aquí),
        // para no dejar un hash de contraseña fijo dentro del repositorio.
        modelBuilder.Entity<Usuario>(entidad =>
        {
            entidad.ToTable("Usuarios", "seguridad");
            entidad.HasKey(u => u.Id);
            entidad.Property(u => u.Nombre).IsRequired().HasMaxLength(150);
            entidad.Property(u => u.Correo).IsRequired().HasMaxLength(150);
            entidad.Property(u => u.ContrasenaHash).IsRequired().HasMaxLength(500);

            // El rol se guarda como texto legible (ADM, REC, ING, GES, CLI).
            entidad.Property(u => u.Rol).HasConversion<string>().HasMaxLength(3);

            // No se permiten dos usuarios con el mismo correo.
            entidad.HasIndex(u => u.Correo).IsUnique();
        });

        // Configuración de la tabla TokensRecuperacion (códigos para recuperar contraseña).
        modelBuilder.Entity<TokenRecuperacion>(entidad =>
        {
            entidad.ToTable("TokensRecuperacion", "seguridad");
            entidad.HasKey(t => t.Id);
            entidad.Property(t => t.CodigoHash).IsRequired().HasMaxLength(500);

            // Al borrar un usuario se borran también sus códigos de recuperación.
            entidad.HasOne(t => t.Usuario)
                .WithMany()
                .HasForeignKey(t => t.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}