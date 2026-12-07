using System.ComponentModel.DataAnnotations;
using EcoTransform.Api.Entities;

namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos que se pueden modificar de un usuario existente.
/// La contraseña es opcional: si viene vacía, se conserva la actual.
/// </summary>
public class UsuarioEditarDto
{
    [Required]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Correo { get; set; } = string.Empty;

    public RolUsuario Rol { get; set; }

    [StringLength(100, MinimumLength = 6)]
    public string? Contrasena { get; set; }
}