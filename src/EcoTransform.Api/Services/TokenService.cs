using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EcoTransform.Api.Entities;
using Microsoft.IdentityModel.Tokens;

namespace EcoTransform.Api.Services;

/// <summary>
/// Genera los tokens JWT que se entregan al usuario al iniciar sesión.
/// El token incluye el identificador, el correo y el rol del usuario.
/// </summary>
public class TokenService
{
    private readonly IConfiguration _configuracion;

    /// <summary>
    /// Recibe la configuración de la aplicación (sección "Jwt" de appsettings.json).
    /// </summary>
    public TokenService(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    /// <summary>
    /// Crea un token JWT firmado para el usuario indicado.
    /// </summary>
    /// <param name="usuario">Usuario que inició sesión correctamente.</param>
    /// <returns>Tupla con el token y su fecha de expiración (UTC).</returns>
    public (string Token, DateTime Expira) GenerarToken(Usuario usuario)
    {
        // Lectura de los parámetros configurados en appsettings.json.
        var clave = _configuracion["Jwt:Clave"]!;
        var emisor = _configuracion["Jwt:Emisor"];
        var audiencia = _configuracion["Jwt:Audiencia"];
        var minutos = int.Parse(_configuracion["Jwt:MinutosExpiracion"] ?? "120");

        // Datos del usuario que viajan dentro del token (claims).
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Email, usuario.Correo),
            new Claim(ClaimTypes.Role, usuario.Rol.ToString())
        };

        // Firma del token con la clave secreta.
        var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
        var credenciales = new SigningCredentials(llave, SecurityAlgorithms.HmacSha256);

        var expira = DateTime.UtcNow.AddMinutes(minutos);

        var token = new JwtSecurityToken(
            issuer: emisor,
            audience: audiencia,
            claims: claims,
            expires: expira,
            signingCredentials: credenciales);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}