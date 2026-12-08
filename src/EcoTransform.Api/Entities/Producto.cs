using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Api.Entities;

/// <summary>
/// Producto que se puede fabricar a partir de material reciclado
/// (por ejemplo: silla de plástico reciclado, baldosa de caucho, compost).
/// </summary>
public class Producto
{
    public int Id { get; set; }

    /// <summary>Nombre del producto.</summary>
    [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre admite máximo 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ruta de transformación del material con el que se fabrica.</summary>
    public RutaMaterial Ruta { get; set; }

    /// <summary>Categoría del producto (por ejemplo: mobiliario, construcción, agricultura).</summary>
    [Required(ErrorMessage = "La categoría del producto es obligatoria.")]
    [StringLength(60, ErrorMessage = "La categoría admite máximo 60 caracteres.")]
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Unidad en la que se mide la producción (por ejemplo: unidad, kg).</summary>
    [Required(ErrorMessage = "La unidad del producto es obligatoria.")]
    [StringLength(20, ErrorMessage = "La unidad admite máximo 20 caracteres.")]
    public string Unidad { get; set; } = "unidad";

    /// <summary>Peso de una unidad del producto, en kilogramos.</summary>
    public decimal PesoUnitarioKg { get; set; }

    [StringLength(500, ErrorMessage = "La descripción admite máximo 500 caracteres.")]
    public string? Descripcion { get; set; }

    /// <summary>Indica si el producto está habilitado para fabricarse.</summary>
    public bool Activo { get; set; } = true;
}