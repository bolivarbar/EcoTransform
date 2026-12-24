namespace EcoTransform.Api.Entities;

/// <summary>
/// Bodega donde se guarda el material.
/// </summary>
public class Almacen
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Ubicacion { get; set; }
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Catálogo de movimientos. El signo indica si suma (1) o resta (-1) a lo disponible.
/// </summary>
public class TipoMovimiento
{
    public int Id { get; set; }

    // ENTRADA, SALIDA, RESERVA, LIBERACION o PERDIDA.
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public short Signo { get; set; }
}

/// <summary>
/// Cada entrada, salida, reserva o pérdida de un lote. No se edita ni se borra.
/// </summary>
public class MovimientoInventario
{
    public int Id { get; set; }
    public int LoteId { get; set; }
    public Lote? Lote { get; set; }
    public int AlmacenId { get; set; }
    public Almacen? Almacen { get; set; }
    public int TipoMovimientoId { get; set; }
    public TipoMovimiento? TipoMovimiento { get; set; }
    public decimal CantidadKg { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public int? RegistradoPorId { get; set; }

    // En una liberación guarda el Id de la reserva original.
    public string? Referencia { get; set; }
    public string? Observaciones { get; set; }
}

/// <summary>
/// Saldo físico actual de un lote en una bodega.
/// </summary>
public class ExistenciaLote
{
    public int Id { get; set; }
    public int LoteId { get; set; }
    public Lote? Lote { get; set; }
    public int AlmacenId { get; set; }
    public Almacen? Almacen { get; set; }
    public decimal CantidadKg { get; set; }
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
}