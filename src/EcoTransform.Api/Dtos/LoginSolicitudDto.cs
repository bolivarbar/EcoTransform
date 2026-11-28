using System.ComponentModel.DataAnnotations;

namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos que envía el cliente para iniciar sesión.
/// </summary>
public class LoginSolicitudDto
{
    /// <summary>Correo electrónico registrado del usuario.</summary>
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña en texto plano (solo viaja en la solicitud, nunca se guarda así).</summary>
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Contrasena { get; set; } = string.Empty;
}