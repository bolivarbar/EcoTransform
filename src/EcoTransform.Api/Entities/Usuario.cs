namespace EcoTransform.Api.Entities;

/// <summary>
/// Usuario del sistema EcoTransform. Se autentica con correo y contraseña
/// y tiene un único rol que define sus permisos en la API.
/// </summary>
public class Usuario
{
    /// <summary>Identificador único del usuario.</summary>
    public int Id { get; set; }

    /// <summary>Nombre completo del usuario.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo electrónico; es único y se usa como nombre de acceso.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>
    /// Hash de la contraseña (nunca se guarda la contraseña en texto plano).
    /// </summary>
    public string ContrasenaHash { get; set; } = string.Empty;

    /// <summary>Rol asignado al usuario (ADM, REC, ING, GES o CLI).</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Indica si la cuenta está activa; false equivale a baja lógica.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Fecha y hora (UTC) en que se creó la cuenta.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    /// <summary>Intentos de inicio de sesión fallidos consecutivos.</summary>
    public int IntentosFallidos { get; set; }

    /// <summary>Fecha y hora (UTC) hasta la que la cuenta está bloqueada; null si no lo está.</summary>
    public DateTime? BloqueadoHasta { get; set; }
}