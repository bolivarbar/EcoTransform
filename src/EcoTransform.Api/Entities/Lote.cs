using System.Text.Json.Serialization;

namespace EcoTransform.Api.Entities;

/// <summary>
/// Estados por los que pasa un lote de material desde su recepción.
/// </summary>
public enum EstadoLote
{
    // Registrado en recepción, pendiente de clasificar.
    Recibido = 1,

    // Cumple los criterios de pureza y contaminación del tipo de material.
    Aceptado = 2,

    // No cumple los criterios y no puede usarse en los procesos.
    Rechazado = 3
}

/// <summary>
/// Lote de material reciclable entregado por un proveedor.
/// </summary>
public class Lote
{
    public int Id { get; set; }

    // Código único del lote, por ejemplo LOT-2026-0001.
    public string Codigo { get; set; } = string.Empty;

    // Proveedor que entregó el lote.
    public int ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }

    // Tipo de material del catálogo al que pertenece el lote.
    public int TipoMaterialId { get; set; }
    public TipoMaterial? TipoMaterial { get; set; }

    // Fecha en que se recibió el lote.
    public DateTime FechaRecepcion { get; set; } = DateTime.UtcNow;

    // Peso del lote en kilogramos.
    public decimal PesoKg { get; set; }

    // Pureza medida del lote (porcentaje).
    public decimal PurezaMedida { get; set; }

    // Contaminación medida del lote (porcentaje).
    public decimal ContaminacionMedida { get; set; }

    public EstadoLote Estado { get; set; } = EstadoLote.Recibido;

    // Motivo de aceptación o rechazo y otras observaciones.
    public string? Observaciones { get; set; }

    // Baja lógica: un lote desactivado no se elimina, solo deja de usarse.
    public bool Activo { get; set; } = true;

    // Usuario que registró el lote (trazabilidad, módulo 12).
    // Es opcional porque los lotes creados antes del login no tienen usuario.
    public int? RegistradoPorId { get; set; }

    // Navegación al usuario; se omite del JSON para no exponer sus datos.
    [JsonIgnore]
    public Usuario? RegistradoPor { get; set; }
}