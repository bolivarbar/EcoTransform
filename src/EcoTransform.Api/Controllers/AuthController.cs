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
public record RegistroSolicitud(
    string? Nombre,
    string? Apellidos,
    string? TipoIdentificacion,
    string? NumeroIdentificacion,
    string? Direccion,
    string? Telefono,
    string? Correo,
    string? Contrasena);

/// <summary>Contraseña definitiva que reemplaza a la clave temporal.</summary>
public record CambiarContrasenaSolicitud(string NuevaContrasena);

/// <summary>Datos para pedir un código de recuperación de contraseña.</summary>
public record OlvideContrasenaSolicitud(string Correo);

/// <summary>Datos para cambiar la contraseña usando el código recibido.</summary>
public record RestablecerContrasenaSolicitud(string Correo, string Codigo, string NuevaContrasena);

/// <summary>
/// Datos que cada usuario puede modificar de su propio perfil.
/// FotoPerfil: null = no cambia, cadena vacía = quitar la foto, otro valor = foto nueva.
/// </summary>
public record PerfilEditarSolicitud(
    string? Nombre,
    string? Apellidos,
    string? TipoIdentificacion,
    string? NumeroIdentificacion,
    string? Direccion,
    string? Telefono,
    string? Correo,
    string? FotoPerfil);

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
    private const string MensajeClaveAnulada =
        "La clave temporal fue anulada. Pida otra al administrador.";

    // La cuenta se bloquea 15 minutos tras 3 contraseñas incorrectas seguidas.
    private const int MaximoFallosLogin = 3;
    private const int MinutosBloqueo = 15;
    private const string MensajeBloqueo =
        "Su cuenta está bloqueada. Intente más tarde o comuníquese con el administrador.";

    // Tamaño máximo de la foto de perfil (en caracteres del texto de la imagen).
    private const int MaximoCaracteresFoto = 500_000;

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

        // Clave temporal anulada: solo el administrador puede generar otra.
        if (usuario.DebeCambiarContrasena && usuario.ContrasenaHash == string.Empty)
        {
            return StatusCode(StatusCodes.Status423Locked, MensajeClaveAnulada);
        }

        // Se compara la contraseña ingresada contra el hash guardado.
        var resultado = _hasher.VerifyHashedPassword(
            usuario, usuario.ContrasenaHash, solicitud.Contrasena);

        if (resultado == PasswordVerificationResult.Failed)
        {
            usuario.IntentosFallidos++;

            // La clave temporal se anula al tercer intento fallido.
            if (usuario.DebeCambiarContrasena && usuario.IntentosFallidos >= MaximoFallosLogin)
            {
                usuario.ContrasenaHash = string.Empty;
                usuario.IntentosFallidos = 0;
                await _contexto.SaveChangesAsync();
                return StatusCode(StatusCodes.Status423Locked, MensajeClaveAnulada);
            }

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
            Rol = usuario.Rol.ToString(),
            DebeCambiarContrasena = usuario.DebeCambiarContrasena
        });
    }

    /// <summary>
    /// Registra una cuenta nueva. Las cuentas creadas aquí siempre son de rol CLI (cliente);
    /// los demás roles los asigna un administrador desde la gestión de usuarios.
    /// </summary>
    /// <param name="solicitud">Datos personales, correo y contraseña de la cuenta.</param>
    [HttpPost("registro")]
    [AllowAnonymous]
    public async Task<IActionResult> Registro(RegistroSolicitud solicitud)
    {
        var error = Validaciones.ValidarPersona(
            solicitud.Nombre, solicitud.Apellidos, solicitud.TipoIdentificacion,
            solicitud.NumeroIdentificacion, solicitud.Direccion, solicitud.Telefono,
            solicitud.Correo);

        if (error is not null)
        {
            return BadRequest(error);
        }

        if (solicitud.Contrasena is null || solicitud.Contrasena.Length < LongitudMinimaContrasena)
        {
            return BadRequest($"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");
        }

        var correo = solicitud.Correo!.Trim().ToLower();
        var numero = solicitud.NumeroIdentificacion!.Trim();

        if (await _contexto.Usuarios.AnyAsync(u => u.Correo.ToLower() == correo))
        {
            return Conflict("Ya existe una cuenta con ese correo.");
        }

        if (await _contexto.Usuarios.AnyAsync(u => u.NumeroIdentificacion == numero))
        {
            return Conflict("Ya existe una cuenta con esa cédula o RUC.");
        }

        // El teléfono es opcional, pero si se ingresa no puede repetirse.
        var telefono = solicitud.Telefono?.Trim();

        if (!string.IsNullOrEmpty(telefono)
            && await _contexto.Usuarios.AnyAsync(u => u.Telefono == telefono))
        {
            return Conflict("Ya existe una cuenta con ese teléfono.");
        }

        var usuario = new Usuario
        {
            Nombre = solicitud.Nombre!.Trim(),
            Apellidos = solicitud.Apellidos!.Trim(),
            TipoIdentificacion = solicitud.TipoIdentificacion,
            NumeroIdentificacion = numero,
            Direccion = solicitud.Direccion!.Trim(),
            Telefono = string.IsNullOrWhiteSpace(solicitud.Telefono) ? null : solicitud.Telefono.Trim(),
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
    /// Genera un código de 6 dígitos para recuperar la contraseña, lo guarda cifrado (hash)
    /// y vence a los 15 minutos. A las cuentas reales se les envía por correo. Las cuentas
    /// de prueba lo muestran en pantalla, solo en modo Development.
    /// </summary>
    /// <param name="solicitud">Correo de la cuenta.</param>
    /// <param name="correoService">Servicio que envía el correo.</param>
    /// <param name="registro">Registro de errores de la API.</param>
    [HttpPost("olvide-contrasena")]
    [AllowAnonymous]
    public async Task<IActionResult> OlvideContrasena(
        OlvideContrasenaSolicitud solicitud,
        [FromServices] CorreoService correoService,
        [FromServices] ILogger<AuthController> registro)
    {
        var correo = solicitud.Correo.Trim().ToLower();

        var usuario = await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo && u.Activo);

        // Mismo aviso exista o no la cuenta, para no revelar quién está registrado.
        const string mensaje = "Si el correo está registrado, se envió un correo de recuperación. El código vence en 15 minutos.";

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

        // Cuentas de prueba: las del dominio del proyecto y dos correos inventados.
        string[] correosInventados = ["roberto.12@gmail.com", "jostic@gmail.com"];
        var esCuentaDePrueba = correo.EndsWith("@ecotransform.com")
            || correosInventados.Contains(correo);

        if (esCuentaDePrueba)
        {
            if (_entorno.IsDevelopment())
            {
                return Ok(new { mensaje = "Código de prueba generado.", codigoDemo = codigo });
            }

            return Ok(new { mensaje });
        }

        try
        {
            await correoService.EnviarCodigoRecuperacionAsync(
                usuario.Correo, usuario.Nombre, codigo, MinutosValidezCodigo);
        }
        catch (Exception error)
        {
            // El detalle queda en la terminal de la API, no se muestra al usuario.
            registro.LogError(error, "No se pudo enviar el correo de recuperación.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "No se pudo enviar el correo. Intente más tarde.");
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
        usuario.DebeCambiarContrasena = false;
        usuario.IntentosFallidos = 0;
        token.Usado = true;
        await _contexto.SaveChangesAsync();

        return Ok(new { mensaje = "Contraseña actualizada. Ya puede iniciar sesión." });
    }

    /// <summary>Cambia la clave temporal por la contraseña definitiva del usuario.</summary>
    [HttpPost("cambiar-contrasena")]
    [Authorize]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaSolicitud solicitud)
    {
        if (solicitud.NuevaContrasena is null || solicitud.NuevaContrasena.Length < LongitudMinimaContrasena)
        {
            return BadRequest($"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");
        }

        var idTexto = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(idTexto, out var id))
        {
            return Unauthorized();
        }

        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null || !usuario.Activo || !usuario.DebeCambiarContrasena)
        {
            return BadRequest("Esta cuenta no tiene una clave temporal pendiente.");
        }

        usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.NuevaContrasena);
        usuario.DebeCambiarContrasena = false;
        usuario.IntentosFallidos = 0;
        await _contexto.SaveChangesAsync();

        return Ok(new { mensaje = "Contraseña creada." });
    }

    /// <summary>Datos de la cuenta que inició sesión (sin contraseña), incluida la foto.</summary>
    [HttpGet("perfil")]
    [Authorize]
    public async Task<IActionResult> Perfil()
    {
        var idTexto = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(idTexto, out var id))
        {
            return Unauthorized();
        }

        var u = await _contexto.Usuarios.FindAsync(id);

        if (u is null || !u.Activo)
        {
            return NotFound();
        }

        return Ok(ConstruirPerfil(u));
    }

    /// <summary>
    /// Permite al usuario modificar sus propios datos: nombres, apellidos,
    /// dirección, teléfono, correo y foto. La cédula/RUC (si ya está registrada)
    /// y el rol no se pueden cambiar aquí.
    /// </summary>
    /// <param name="solicitud">Datos nuevos del perfil.</param>
    [HttpPut("perfil")]
    [Authorize]
    public async Task<IActionResult> EditarPerfil(PerfilEditarSolicitud solicitud)
    {
        var idTexto = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(idTexto, out var id))
        {
            return Unauthorized();
        }

        var u = await _contexto.Usuarios.FindAsync(id);

        if (u is null || !u.Activo)
        {
            return NotFound();
        }

        // Si ya tiene cédula o RUC registrado, no puede cambiarlo desde su perfil.
        var tieneIdentificacion = !string.IsNullOrWhiteSpace(u.NumeroIdentificacion);

        if (tieneIdentificacion)
        {
            var numeroEnviado = solicitud.NumeroIdentificacion?.Trim();
            var tipoEnviado = solicitud.TipoIdentificacion?.Trim();

            if (!string.Equals(numeroEnviado, u.NumeroIdentificacion, StringComparison.Ordinal)
                || (!string.IsNullOrWhiteSpace(u.TipoIdentificacion)
                    && !string.Equals(tipoEnviado, u.TipoIdentificacion, StringComparison.Ordinal)))
            {
                return BadRequest("La cédula o el RUC no se puede modificar.");
            }
        }

        var tipoEfectivo = !string.IsNullOrWhiteSpace(u.TipoIdentificacion)
            ? u.TipoIdentificacion
            : solicitud.TipoIdentificacion;
        var numeroEfectivo = tieneIdentificacion
            ? u.NumeroIdentificacion
            : solicitud.NumeroIdentificacion;

        // Se reutilizan las mismas reglas del registro.
        var error = Validaciones.ValidarPersona(
            solicitud.Nombre, solicitud.Apellidos, tipoEfectivo,
            numeroEfectivo, solicitud.Direccion, solicitud.Telefono,
            solicitud.Correo);

        if (error is not null)
        {
            return BadRequest(error);
        }

        var correo = solicitud.Correo!.Trim().ToLower();
        var numero = numeroEfectivo!.Trim();
        var telefono = solicitud.Telefono?.Trim();

        // El correo, la cédula o RUC y el teléfono no pueden ser de otra cuenta.
        if (await _contexto.Usuarios.AnyAsync(x => x.Id != u.Id && x.Correo.ToLower() == correo))
        {
            return Conflict("Ya existe una cuenta con ese correo.");
        }

        if (!tieneIdentificacion
            && await _contexto.Usuarios.AnyAsync(x => x.Id != u.Id && x.NumeroIdentificacion == numero))
        {
            return Conflict("Ya existe una cuenta con esa cédula o RUC.");
        }

        if (!string.IsNullOrEmpty(telefono)
            && await _contexto.Usuarios.AnyAsync(x => x.Id != u.Id && x.Telefono == telefono))
        {
            return Conflict("Ya existe una cuenta con ese teléfono.");
        }

        // Foto: null = no cambia, vacía = quitar, otro valor = foto nueva.
        if (solicitud.FotoPerfil is not null)
        {
            if (string.IsNullOrWhiteSpace(solicitud.FotoPerfil))
            {
                u.FotoPerfil = null;
            }
            else if (!solicitud.FotoPerfil.StartsWith("data:image/"))
            {
                return BadRequest("El archivo seleccionado no es una imagen válida.");
            }
            else if (solicitud.FotoPerfil.Length > MaximoCaracteresFoto)
            {
                return BadRequest("La foto es demasiado grande. Elija una imagen más pequeña.");
            }
            else
            {
                u.FotoPerfil = solicitud.FotoPerfil;
            }
        }

        u.Nombre = solicitud.Nombre!.Trim();
        u.Apellidos = solicitud.Apellidos!.Trim();
        if (!tieneIdentificacion)
        {
            u.NumeroIdentificacion = numero;
        }
        if (string.IsNullOrWhiteSpace(u.TipoIdentificacion))
        {
            u.TipoIdentificacion = tipoEfectivo;
        }
        u.Direccion = solicitud.Direccion!.Trim();
        u.Telefono = string.IsNullOrEmpty(telefono) ? null : telefono;
        u.Correo = correo;

        await _contexto.SaveChangesAsync();

        return Ok(new { mensaje = "Perfil actualizado.", perfil = ConstruirPerfil(u) });
    }

    /// <summary>Arma los datos del perfil que se devuelven a la pantalla (sin contraseña).</summary>
    private static object ConstruirPerfil(Usuario u) => new
    {
        u.Nombre,
        u.Apellidos,
        u.TipoIdentificacion,
        u.NumeroIdentificacion,
        u.Direccion,
        u.Telefono,
        u.Correo,
        Rol = u.Rol.ToString(),
        u.FechaRegistro,
        u.FotoPerfil
    };
}