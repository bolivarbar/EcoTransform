namespace EcoTransform.Api.Entities;

/// <summary>
/// Producto que se puede fabricar a partir de material reciclado
/// (por ejemplo: silla de plástico reciclado, baldosa de caucho, compost).
/// </summary>
public class Producto
{
    public int Id { get; set; }

    // Nombre del producto.
    public string Nombre { get; set; } = string.Empty;

    // Ruta de transformación del material con el que se fabrica.
    public RutaMaterial Ruta { get; set; }

    // Categoría del producto (por ejemplo: mobiliario, construcción, agricultura).
    public string Categoria { get; set; } = string.Empty;

    // Unidad en la que se mide la producción (por ejemplo: unidad, kg).
    public string Unidad { get; set; } = "unidad";

    // Peso de una unidad del producto, en kilogramos.
    public decimal PesoUnitarioKg { get; set; }

    public string? Descripcion { get; set; }

    // Indica si el producto está habilitado para fabricarse.
    public bool Activo { get; set; } = true;
}