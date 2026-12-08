using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Api.Entities;

/// <summary>
/// Proveedor que entrega material reciclable (plástico, caucho de neumáticos u orgánicos).
/// </summary>
public class Proveedor
{
    private string? _correo;

    public int Id { get; set; }

    /// <summary>Nombre o razón social del proveedor.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre admite máximo 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cédula o RUC del proveedor.</summary>
    [Required(ErrorMessage = "La identificación es obligatoria.")]
    [StringLength(20, ErrorMessage = "La identificación admite máximo 20 caracteres.")]
    public string Identificacion { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "El teléfono admite máximo 20 caracteres.")]
    public string? Telefono { get; set; }

    /// <summary>Correo opcional; si llega vacío se guarda como nulo.</summary>
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [StringLength(150, ErrorMessage = "El correo admite máximo 150 caracteres.")]
    public string? Correo
    {
        get => _correo;
        set => _correo = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    [StringLength(250, ErrorMessage = "La dirección admite máximo 250 caracteres.")]
    public string? Direccion { get; set; }

    /// <summary>Indica si el proveedor está habilitado para registrar entregas.</summary>
    public bool Activo { get; set; } = true;

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}