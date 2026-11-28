using EcoTransform.Api.Data;
using EcoTransform.Api.Dtos;
using EcoTransform.Api.Entities;
using EcoTransform.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Controlador de autenticación: permite iniciar sesión y obtener un token JWT.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;
    private readonly TokenService _tokenService;
    private readonly PasswordHasher<Usuario> _hasher = new();

    /// <summary>
    /// Recibe el contexto de base de datos y el servicio que genera los tokens.
    /// </summary>
    public AuthController(EcoTransformDbContext contexto, TokenService tokenService)
    {
        _contexto = contexto;
        _tokenService = tokenService;
    }

    /// <summary>
    /// Inicia sesión con correo y contraseña. Si son correctos, devuelve un token JWT
    /// junto con los datos básicos del usuario y su rol.
    /// </summary>
    /// <param name="solicitud">Correo y contraseña del usuario.</param>
    /// <returns>200 con el token; 401 si las credenciales no son válidas.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginRespuestaDto>> Login(LoginSolicitudDto solicitud)
    {
        // Se busca el usuario por correo (sin distinguir mayúsculas).
        var correo = solicitud.Correo.Trim().ToLower();
        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo);

        // Mensaje genérico: no se revela si falló el correo o la contraseña.
        const string mensajeError = "Correo o contraseña incorrectos.";

        if (usuario == null || !usuario.Activo)
        {
            return Unauthorized(new { mensaje = mensajeError });
        }

        // Se compara la contraseña ingresada contra el hash guardado.
        var resultado = _hasher.VerifyHashedPassword(
            usuario, usuario.ContrasenaHash, solicitud.Contrasena);

        if (resultado == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { mensaje = mensajeError });
        }

        // Credenciales correctas: se genera el token y se arma la respuesta.
        var (token, expira) = _tokenService.GenerarToken(usuario);

        return Ok(new LoginRespuestaDto
        {
            Token = token,
            Expira = expira,
            UsuarioId = usuario.Id,
            Nombre = usuario.Nombre,
            Correo = usuario.Correo,
            Rol = usuario.Rol.ToString()
        });
    }
}