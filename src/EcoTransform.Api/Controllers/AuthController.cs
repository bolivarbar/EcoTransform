using System.Net.Mail;
using System.Security.Cryptography;
using EcoTransform.Api.Data;
using EcoTransform.Api.Dtos;
using EcoTransform.Api.Entities;
using EcoTransform.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>Datos para crear una cuenta nueva desde la pantalla de login.</summary>
public record RegistroSolicitud(string Nombre, string Correo, string Contrasena);

/// <summary>Datos para pedir un código de recuperación de contraseña.</summary>
public record OlvideContrasenaSolicitud(string Correo);

/// <summary>Datos para cambiar la contraseña usando el código recibido.</summary>
public record RestablecerContrasenaSolicitud(string Correo, string Codigo, string NuevaContrasena);

/// <summary>
/// Controlador de autenticación: inicio de sesión (token JWT), registro de cuentas
/// y recuperación de contraseña con código temporal.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    // El código de recuperación vale 15 minutos y admite 5 intentos.
    private const int MinutosValidezCodigo = 15;
    private const int MaximoIntentos = 5;
    private const int LongitudMinimaContrasena = 8;

    // La cuenta se bloquea 15 minutos tras 3 contraseñas incorrectas seguidas.
    private const int MaximoFallosLogin = 3;
    private const int MinutosBloqueo = 15;
    private const string MensajeBloqueo =
        "Su cuenta está bloqueada. Intente más tarde o comuníquese con el administrador.";

    private readonly EcoTransformDbContext _contexto;
    private readonly TokenService _tokenService;
    private readonly IWebHostEnvironment _entorno;
    private readonly PasswordHasher<Usuario> _hasher = new();

    /// <summary>
    /// Recibe el contexto de base de datos, el servicio que genera los tokens
    /// y el entorno de ejecución (Development o Production).
    /// </summary>
    public AuthController(
        EcoTransformDbContext contexto,
        TokenService tokenService,
        IWebHostEnvironment entorno)
    {
        _contexto = contexto;
        _tokenService = tokenService;
        _entorno = entorno;
    }

    /// <summary>
    /// Inicia sesión con correo y contraseña. Si son correctos, devuelve un token JWT
    /// junto con los datos básicos del usuario y su rol.
    /// </summary>
    /// <param name="solicitud">Correo y contraseña del usuario.</param>
    /// <returns>200 con el token; 401 si las credenciales no son válidas; 423 si está bloqueada.</returns>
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

        // Mientras dure el bloqueo no se revisa la contraseña.
        if (usuario.BloqueadoHasta > DateTime.UtcNow)
        {
            return StatusCode(StatusCodes.Status423Locked, MensajeBloqueo);
        }

        // Se compara la contraseña ingresada contra el hash guardado.
        var resultado = _hasher.VerifyHashedPassword(
            usuario, usuario.ContrasenaHash, solicitud.Contrasena);

        if (resultado == PasswordVerificationResult.Failed)
        {
            usuario.IntentosFallidos++;

            if (usuario.IntentosFallidos >= MaximoFallosLogin)
            {
                // Se bloquea y el contador vuelve a cero para después del bloqueo.
                usuario.BloqueadoHasta = DateTime.UtcNow.AddMinutes(MinutosBloqueo);
                usuario.IntentosFallidos = 0;
                await _contexto.SaveChangesAsync();
                return StatusCode(StatusCodes.Status423Locked, MensajeBloqueo);
            }

            // Se informa cuántos intentos quedan antes del bloqueo.
            var restantes = MaximoFallosLogin - usuario.IntentosFallidos;
            await _contexto.SaveChangesAsync();
            return Unauthorized(new
            {
                mensaje = $"{mensajeError} Le quedan {restantes} intento(s) antes del bloqueo."
            });
        }

        // Credenciales correctas: se limpian los fallos anteriores.
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _contexto.SaveChangesAsync();

        // Se genera el token y se arma la respuesta.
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

    /// <summary>
    /// Registra una cuenta nueva. Las cuentas creadas aquí siempre son de rol CLI (cliente);
    /// los demás roles los asigna un administrador desde la gestión de usuarios.
    /// </summary>
    /// <param name="solicitud">Nombre, correo y contraseña de la cuenta.</param>
    [HttpPost("registro")]
    [AllowAnonymous]
    public async Task<IActionResult> Registro(RegistroSolicitud solicitud)
    {
        var nombre = solicitud.Nombre.Trim();
        var correo = solicitud.Correo.Trim().ToLower();

        // El máximo coincide con la columna Nombre de seguridad.Usuarios.
        if (nombre.Length < 3 || nombre.Length > 100)
        {
            return BadRequest("Escriba su nombre completo (entre 3 y 100 caracteres).");
        }

        // El máximo coincide con la columna Correo de seguridad.Usuarios.
        if (correo.Length > 150 || !CorreoValido(correo))
        {
            return BadRequest("El correo no tiene un formato válido o supera los 150 caracteres.");
        }

        if (solicitud.Contrasena.Length < LongitudMinimaContrasena)
        {
            return BadRequest($"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");
        }

        var existe = await _contexto.Usuarios.AnyAsync(u => u.Correo.ToLower() == correo);

        if (existe)
        {
            return Conflict("Ya existe una cuenta con ese correo.");
        }

        var usuario = new Usuario
        {
            Nombre = nombre,
            Correo = correo,
            Rol = RolUsuario.CLI,
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        // La contraseña se guarda como hash, nunca en texto plano.
        usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.Contrasena);

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();

        return Ok(new { mensaje = "Cuenta creada. Ya puede iniciar sesión." });
    }

    /// <summary>
    /// Genera un código de 6 dígitos para recuperar la contraseña. El código se guarda
    /// cifrado (hash) y vence a los 15 minutos. La respuesta es la misma exista o no el
    /// correo, para no revelar qué cuentas están registradas.
    /// Como el proyecto no tiene servidor de correo, en Development la respuesta incluye
    /// el código para poder probar el flujo; en producción se enviaría por correo.
    /// </summary>
    /// <param name="solicitud">Correo de la cuenta.</param>
    [HttpPost("olvide-contrasena")]
    [AllowAnonymous]
    public async Task<IActionResult> OlvideContrasena(OlvideContrasenaSolicitud solicitud)
    {
        var correo = solicitud.Correo.Trim().ToLower();

        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo && u.Activo);

        const string mensaje = "Si el correo está registrado, se generó un código de recuperación válido por 15 minutos.";

        if (usuario is null)
        {
            return Ok(new { mensaje });
        }

        // Los códigos anteriores que seguían vigentes quedan anulados.
        var anteriores = await _contexto.TokensRecuperacion
            .Where(t => t.UsuarioId == usuario.Id && !t.Usado)
            .ToListAsync();

        foreach (var anterior in anteriores)
        {
            anterior.Usado = true;
        }

        // Código aleatorio de 6 dígitos generado con un generador criptográfico.
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        _contexto.TokensRecuperacion.Add(new TokenRecuperacion
        {
            UsuarioId = usuario.Id,
            CodigoHash = _hasher.HashPassword(usuario, codigo),
            FechaCreacion = DateTime.UtcNow,
            FechaExpira = DateTime.UtcNow.AddMinutes(MinutosValidezCodigo)
        });

        await _contexto.SaveChangesAsync();

        // Solo en desarrollo se devuelve el código (no hay servidor de correo).
        if (_entorno.IsDevelopment())
        {
            return Ok(new { mensaje, codigoDemo = codigo });
        }

        return Ok(new { mensaje });
    }

    /// <summary>
    /// Cambia la contraseña si el código es correcto, no venció y no superó los intentos.
    /// </summary>
    /// <param name="solicitud">Correo, código de 6 dígitos y contraseña nueva.</param>
    [HttpPost("restablecer-contrasena")]
    [AllowAnonymous]
    public async Task<IActionResult> RestablecerContrasena(RestablecerContrasenaSolicitud solicitud)
    {
        const string mensajeInvalido = "El código es incorrecto o ya venció.";

        if (solicitud.NuevaContrasena.Length < LongitudMinimaContrasena)
        {
            return BadRequest($"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");
        }

        var correo = solicitud.Correo.Trim().ToLower();

        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo && u.Activo);

        if (usuario is null)
        {
            return BadRequest(mensajeInvalido);
        }

        // Se toma el código más reciente que siga vigente.
        var ahora = DateTime.UtcNow;
        var token = await _contexto.TokensRecuperacion
            .Where(t => t.UsuarioId == usuario.Id && !t.Usado
                        && t.FechaExpira > ahora && t.Intentos < MaximoIntentos)
            .OrderByDescending(t => t.FechaCreacion)
            .FirstOrDefaultAsync();

        if (token is null)
        {
            return BadRequest(mensajeInvalido);
        }

        var resultado = _hasher.VerifyHashedPassword(
            usuario, token.CodigoHash, solicitud.Codigo.Trim());

        if (resultado == PasswordVerificationResult.Failed)
        {
            // Cada error suma un intento; al llegar al máximo el código se anula.
            token.Intentos++;
            await _contexto.SaveChangesAsync();
            return BadRequest(mensajeInvalido);
        }

        usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.NuevaContrasena);
        token.Usado = true;
        await _contexto.SaveChangesAsync();

        return Ok(new { mensaje = "Contraseña actualizada. Ya puede iniciar sesión." });
    }

    /// <summary>Comprueba que el texto tenga formato de correo electrónico.</summary>
    private static bool CorreoValido(string correo)
    {
        try
        {
            return new MailAddress(correo).Address == correo;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}