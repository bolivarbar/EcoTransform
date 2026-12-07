namespace EcoTransform.Api.Entities;

/// <summary>
/// Código temporal para recuperar la contraseña de un usuario.
/// El código nunca se guarda en texto plano: solo su hash.
/// </summary>
public class TokenRecuperacion
{
    public int Id { get; set; }

    // Usuario que pidió recuperar su contraseña.
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    // Hash del código de 6 dígitos (mismo algoritmo que las contraseñas).
    public string CodigoHash { get; set; } = string.Empty;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    // El código vence 15 minutos después de crearse.
    public DateTime FechaExpira { get; set; }

    // Se marca como usado cuando la contraseña ya fue cambiada.
    public bool Usado { get; set; }

    // Intentos fallidos de ingresar el código (máximo 5).
    public int Intentos { get; set; }
}