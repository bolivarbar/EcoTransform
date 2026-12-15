namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos de un usuario que la API devuelve al cliente.
/// Por seguridad no incluye la contraseña ni su hash.
/// </summary>
public class UsuarioRespuestaDto
{
    /// <summary>Identificador único del usuario.</summary>
    public int Id { get; set; }

    /// <summary>Nombres del usuario.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Apellidos del usuario.</summary>
    public string? Apellidos { get; set; }

    /// <summary>Tipo de identificación: CEDULA o RUC.</summary>
    public string? TipoIdentificacion { get; set; }

    /// <summary>Número de cédula o RUC.</summary>
    public string? NumeroIdentificacion { get; set; }

    /// <summary>Dirección de domicilio.</summary>
    public string? Direccion { get; set; }

    /// <summary>Teléfono de contacto.</summary>
    public string? Telefono { get; set; }

    /// <summary>Correo electrónico del usuario.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol del usuario (ADM, REC, ING, GES o CLI).</summary>
    public string Rol { get; set; } = string.Empty;

    /// <summary>Indica si la cuenta está activa.</summary>
    public bool Activo { get; set; }

    /// <summary>Fecha y hora (UTC) en que se creó la cuenta.</summary>
    public DateTime FechaRegistro { get; set; }

    /// <summary>Indica si la cuenta está bloqueada en este momento por intentos fallidos.</summary>
    public bool Bloqueado { get; set; }
}