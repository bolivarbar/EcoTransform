using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Api.Entities;

/// <summary>
/// Tipo de material del catálogo (por ejemplo: PET, HDPE, caucho granulado, residuo de cocina).
/// Define los criterios con los que se acepta o rechaza un lote.
/// </summary>
public class TipoMaterial
{
    public int Id { get; set; }

    /// <summary>Nombre del tipo de material.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite máximo 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ruta de transformación a la que pertenece (plástico, caucho u orgánico).</summary>
    public RutaMaterial Ruta { get; set; }

    [StringLength(300, ErrorMessage = "La descripción admite máximo 300 caracteres.")]
    public string? Descripcion { get; set; }

    /// <summary>Pureza mínima (en porcentaje) para aceptar un lote de este material.</summary>
    public decimal PurezaMinima { get; set; }

    /// <summary>Contaminación máxima (en porcentaje) tolerada para aceptar un lote.</summary>
    public decimal ContaminacionMaxima { get; set; }

    /// <summary>Indica si el tipo de material está disponible en el catálogo.</summary>
    public bool Activo { get; set; } = true;
}