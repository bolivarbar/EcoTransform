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
/// Gestión de usuarios del sistema (módulo 01). Solo el rol ADM puede usarla.
/// Nunca devuelve el hash de la contraseña: usa UsuarioRespuestaDto.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADM")]
public class UsuariosController : ControllerBase
{
    private const string MensajeUltimoAdmin =
        "Es el único administrador activo. Cree otro administrador antes de eliminarlo o cambiar su rol.";

    private readonly EcoTransformDbContext _contexto;
    private readonly PasswordHasher<Usuario> _hasher = new();

    /// <summary>
    /// Recibe el contexto de base de datos mediante inyección de dependencias.
    /// </summary>
    public UsuariosController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Convierte un usuario en el DTO que se devuelve al cliente (sin contraseña).
    /// </summary>
    private static UsuarioRespuestaDto ADto(Usuario u) => new()
    {
        Id = u.Id,
        Nombre = u.Nombre,
        Apellidos = u.Apellidos,
        TipoIdentificacion = u.TipoIdentificacion,
        NumeroIdentificacion = u.NumeroIdentificacion,
        Direccion = u.Direccion,
        Telefono = u.Telefono,
        Correo = u.Correo,
        Rol = u.Rol.ToString(),
        Activo = u.Activo,
        FechaRegistro = u.FechaRegistro,
        Bloqueado = u.BloqueadoHasta > DateTime.UtcNow
    };

    /// <summary>Lista todos los usuarios ordenados por nombre.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioRespuestaDto>>> Listar()
    {
        var usuarios = await _contexto.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.Nombre)
            .ToListAsync();

        return Ok(usuarios.Select(ADto));
    }

    /// <summary>Consulta un usuario por su Id.</summary>
    /// <param name="id">Identificador del usuario.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioRespuestaDto>> ObtenerPorId(int id)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        return usuario is null ? NotFound() : Ok(ADto(usuario));
    }

    /// <summary>
    /// Registra un usuario nuevo. No se repiten el correo ni la identificación.
    /// </summary>
    /// <param name="solicitud">Datos del usuario y su contraseña inicial.</param>
    [HttpPost]
    public async Task<ActionResult<UsuarioRespuestaDto>> Crear(UsuarioCrearDto solicitud)
    {
        if (!Enum.IsDefined(solicitud.Rol))
        {
            return BadRequest("El rol indicado no es válido.");
        }

        var error = Validaciones.ValidarPersona(
            solicitud.Nombre, solicitud.Apellidos, solicitud.TipoIdentificacion,
            solicitud.NumeroIdentificacion, solicitud.Direccion, solicitud.Telefono,
            solicitud.Correo);

        if (error is not null)
        {
            return BadRequest(error);
        }

        var correo = solicitud.Correo.Trim().ToLower();
        var numero = solicitud.NumeroIdentificacion!.Trim();

        if (await _contexto.Usuarios.AnyAsync(u => u.Correo.ToLower() == correo))
        {
            return Conflict("Ya existe un usuario con ese correo.");
        }

        if (await _contexto.Usuarios.AnyAsync(u => u.NumeroIdentificacion == numero))
        {
            return Conflict("Ya existe un usuario con esa cédula o RUC.");
        }

        // El teléfono es opcional, pero si se ingresa no puede repetirse.
        var telefono = solicitud.Telefono?.Trim();

        if (!string.IsNullOrEmpty(telefono)
            && await _contexto.Usuarios.AnyAsync(u => u.Telefono == telefono))
        {
            return Conflict("Ya existe un usuario con ese teléfono.");
        }

        var usuario = new Usuario
        {
            Nombre = solicitud.Nombre.Trim(),
            Apellidos = solicitud.Apellidos!.Trim(),
            TipoIdentificacion = solicitud.TipoIdentificacion,
            NumeroIdentificacion = numero,
            Direccion = solicitud.Direccion!.Trim(),
            Telefono = string.IsNullOrWhiteSpace(solicitud.Telefono) ? null : solicitud.Telefono.Trim(),
            Correo = correo,
            Rol = solicitud.Rol,
            Activo = true,
            DebeCambiarContrasena = true,
            FechaRegistro = DateTime.UtcNow
        };

        // La contraseña se guarda como hash, nunca en texto plano.
        usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.Contrasena);

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = usuario.Id }, ADto(usuario));
    }

    /// <summary>
    /// Desactiva un usuario (baja lógica). Siempre debe quedar un administrador activo.
    /// </summary>
    /// <param name="id">Identificador del usuario a desactivar.</param>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null)
        {
            return NotFound();
        }

        if (await EsUltimoAdministrador(usuario))
        {
            return BadRequest(MensajeUltimoAdmin);
        }

        // Evita que un administrador se desactive a sí mismo.
        if (IdActual() == usuario.Id.ToString())
        {
            return BadRequest("No puede desactivar su propia cuenta.");
        }

        usuario.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Edita los datos, el rol y (opcionalmente) la contraseña de un usuario.
    /// </summary>
    /// <param name="id">Identificador del usuario a editar.</param>
    /// <param name="solicitud">Nuevos datos del usuario.</param>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioRespuestaDto>> Editar(int id, UsuarioEditarDto solicitud)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null)
        {
            return NotFound();
        }

        if (!Enum.IsDefined(solicitud.Rol))
        {
            return BadRequest("El rol indicado no es válido.");
        }

        var error = Validaciones.ValidarPersona(
            solicitud.Nombre, solicitud.Apellidos, solicitud.TipoIdentificacion,
            solicitud.NumeroIdentificacion, solicitud.Direccion, solicitud.Telefono,
            solicitud.Correo);

        if (error is not null)
        {
            return BadRequest(error);
        }

        var correo = solicitud.Correo.Trim().ToLower();
        var numero = solicitud.NumeroIdentificacion!.Trim();

        if (await _contexto.Usuarios.AnyAsync(u => u.Id != id && u.Correo.ToLower() == correo))
        {
            return Conflict("Ya existe otro usuario con ese correo.");
        }

        if (await _contexto.Usuarios.AnyAsync(u => u.Id != id && u.NumeroIdentificacion == numero))
        {
            return Conflict("Ya existe otro usuario con esa cédula o RUC.");
        }

        // El teléfono no puede pertenecer a otro usuario.
        var telefono = solicitud.Telefono?.Trim();

        if (!string.IsNullOrEmpty(telefono)
            && await _contexto.Usuarios.AnyAsync(u => u.Id != id && u.Telefono == telefono))
        {
            return Conflict("Ya existe otro usuario con ese teléfono.");
        }

        // La clave temporal es para otros usuarios, no para la propia cuenta.
        if (!string.IsNullOrWhiteSpace(solicitud.Contrasena) && IdActual() == usuario.Id.ToString())
        {
            return BadRequest("Para cambiar su propia contraseña use la opción de contraseña olvidada.");
        }

        if (solicitud.Rol != RolUsuario.ADM)
        {
            if (await EsUltimoAdministrador(usuario))
            {
                return BadRequest(MensajeUltimoAdmin);
            }

            // Un administrador no puede quitarse a sí mismo el rol.
            if (IdActual() == usuario.Id.ToString())
            {
                return BadRequest("No puede cambiar su propio rol de administrador.");
            }
        }

        usuario.Nombre = solicitud.Nombre.Trim();
        usuario.Apellidos = solicitud.Apellidos!.Trim();
        usuario.TipoIdentificacion = solicitud.TipoIdentificacion;
        usuario.NumeroIdentificacion = numero;
        usuario.Direccion = solicitud.Direccion!.Trim();
        usuario.Telefono = string.IsNullOrWhiteSpace(solicitud.Telefono) ? null : solicitud.Telefono.Trim();
        usuario.Correo = correo;
        usuario.Rol = solicitud.Rol;

        // Solo se cambia la contraseña si se envía una nueva.
        if (!string.IsNullOrWhiteSpace(solicitud.Contrasena))
        {
            usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.Contrasena);
            // La clave puesta por el administrador es temporal y reinicia los intentos.
            usuario.DebeCambiarContrasena = true;
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
        }

        await _contexto.SaveChangesAsync();

        return Ok(ADto(usuario));
    }

    /// <summary>Reactiva un usuario que fue desactivado.</summary>
    /// <param name="id">Identificador del usuario a reactivar.</param>
    [HttpPut("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int id)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null)
        {
            return NotFound();
        }

        usuario.Activo = true;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Quita el bloqueo por intentos fallidos de inicio de sesión.</summary>
    /// <param name="id">Identificador del usuario a desbloquear.</param>
    [HttpPut("{id:int}/desbloquear")]
    public async Task<IActionResult> Desbloquear(int id)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null)
        {
            return NotFound();
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Id del usuario que hace la solicitud, tomado del token.</summary>
    private string? IdActual() =>
        User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

    /// <summary>Indica si es el único administrador activo que queda.</summary>
    private async Task<bool> EsUltimoAdministrador(Usuario usuario) =>
        usuario.Rol == RolUsuario.ADM && usuario.Activo
        && !await _contexto.Usuarios.AnyAsync(
            u => u.Id != usuario.Id && u.Rol == RolUsuario.ADM && u.Activo);
}