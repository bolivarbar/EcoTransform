namespace EcoTransform.Api.Dtos;

/// <summary>
/// Datos que devuelve la API cuando el inicio de sesión es correcto.
/// El cliente (Angular) guarda el token y lo envía en cada solicitud posterior.
/// </summary>
public class LoginRespuestaDto
{
    /// <summary>Token JWT firmado que identifica al usuario.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>Fecha y hora (UTC) en que el token deja de ser válido.</summary>
    public DateTime Expira { get; set; }

    /// <summary>Identificador del usuario autenticado.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Nombre completo del usuario autenticado.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo del usuario autenticado.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol del usuario (ADM, REC, ING, GES o CLI), usado por el cliente para mostrar u ocultar opciones.</summary>
    public string Rol { get; set; } = string.Empty;

    /// <summary>Indica que entró con clave temporal y debe crear su contraseña.</summary>
    public bool DebeCambiarContrasena { get; set; }
}