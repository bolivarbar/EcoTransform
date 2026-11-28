using System.ComponentModel.DataAnnotations;
using EcoTransform.Api.Entities;

namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos necesarios para registrar un usuario nuevo en el sistema.
/// </summary>
public class UsuarioCrearDto
{
    /// <summary>Nombre completo del usuario.</summary>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo electrónico; debe ser único en el sistema.</summary>
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El correo no puede superar los 150 caracteres.")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña en texto plano; se convierte en hash antes de guardarse.</summary>
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Rol que tendrá el usuario (ADM, REC, ING, GES o CLI).</summary>
    [Required(ErrorMessage = "El rol es obligatorio.")]
    public RolUsuario Rol { get; set; }
}