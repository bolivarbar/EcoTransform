using System.ComponentModel.DataAnnotations;
using EcoTransform.Api.Entities;

namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos que se pueden modificar de un usuario existente.
/// La contraseña es opcional: si viene vacía, se conserva la actual.
/// </summary>
public class UsuarioEditarDto
{
    /// <summary>Nombre completo del usuario.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo electrónico; debe ser único en el sistema.</summary>
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El correo no puede superar los 150 caracteres.")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol del usuario (ADM, REC, ING, GES o CLI).</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Contraseña nueva (opcional).</summary>
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string? Contrasena { get; set; }
}