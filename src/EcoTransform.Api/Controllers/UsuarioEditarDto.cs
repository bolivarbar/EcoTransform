using System.ComponentModel.DataAnnotations;
using EcoTransform.Api.Entities;

namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos que se pueden modificar de un usuario existente.
/// La contraseña es opcional: si viene vacía, se conserva la actual.
/// </summary>
public class UsuarioEditarDto
{
    /// <summary>Nombres del usuario.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos del usuario.</summary>
    public string? Apellidos { get; set; }

    /// <summary>Tipo de identificación: CEDULA o RUC.</summary>
    public string? TipoIdentificacion { get; set; }

    /// <summary>Número de cédula o RUC.</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Dirección de domicilio.</summary>
    public string? Direccion { get; set; }

    /// <summary>Teléfono (opcional).</summary>
    public string? Telefono { get; set; }

    /// <summary>Correo electrónico; debe ser único en el sistema.</summary>
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [StringLength(150, ErrorMessage = "El correo no puede superar los 150 caracteres.")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol del usuario (ADM, REC, ING, GES o CLI).</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Contraseña nueva (opcional).</summary>
    [RegularExpression(@"^[0-9]{6}$", ErrorMessage = "La clave temporal debe tener exactamente 6 dígitos.")]
    public string? Contrasena { get; set; }
}