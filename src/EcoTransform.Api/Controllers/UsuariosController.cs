using EcoTransform.Api.Data;
using EcoTransform.Api.Dtos;
using EcoTransform.Api.Entities;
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
        Correo = u.Correo,
        Rol = u.Rol.ToString(),
        Activo = u.Activo,
        FechaRegistro = u.FechaRegistro,
        Bloqueado = u.BloqueadoHasta > DateTime.UtcNow
    };

    /// <summary>
    /// Lista todos los usuarios ordenados por nombre.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioRespuestaDto>>> Listar()
    {
        var usuarios = await _contexto.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.Nombre)
            .ToListAsync();

        return Ok(usuarios.Select(ADto));
    }

    /// <summary>
    /// Consulta un usuario por su Id.
    /// </summary>
    /// <param name="id">Identificador del usuario.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioRespuestaDto>> ObtenerPorId(int id)
    {
        var usuario = await _contexto.Usuarios.FindAsync(id);

        if (usuario is null)
        {
            return NotFound();
        }

        return Ok(ADto(usuario));
    }

    /// <summary>
    /// Registra un usuario nuevo. El correo no puede repetirse.
    /// </summary>
    /// <param name="solicitud">Datos del usuario y su contraseña inicial.</param>
    [HttpPost]
    public async Task<ActionResult<UsuarioRespuestaDto>> Crear(UsuarioCrearDto solicitud)
    {
        // El rol debe ser uno de los 5 definidos.
        if (!Enum.IsDefined(solicitud.Rol))
        {
            return BadRequest("El rol indicado no es válido.");
        }

        var correo = solicitud.Correo.Trim().ToLower();

        var existe = await _contexto.Usuarios.AnyAsync(u => u.Correo.ToLower() == correo);

        if (existe)
        {
            return Conflict("Ya existe un usuario con ese correo.");
        }

        var usuario = new Usuario
        {
            Nombre = solicitud.Nombre.Trim(),
            Correo = correo,
            Rol = solicitud.Rol,
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        // La contraseña se guarda como hash, nunca en texto plano.
        usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.Contrasena);

        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = usuario.Id }, ADto(usuario));
    }

    /// <summary>
    /// Desactiva un usuario (baja lógica). Un administrador no puede desactivarse a sí mismo.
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

        // Evita que el administrador se bloquee a sí mismo.
        var idActual = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (idActual == usuario.Id.ToString())
        {
            return BadRequest("No puede desactivar su propia cuenta.");
        }

        usuario.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Edita nombre, correo, rol y (opcionalmente) la contraseña de un usuario.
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

        var correo = solicitud.Correo.Trim().ToLower();

        // El correo no puede coincidir con el de otro usuario.
        var existe = await _contexto.Usuarios
            .AnyAsync(u => u.Id != id && u.Correo.ToLower() == correo);

        if (existe)
        {
            return Conflict("Ya existe otro usuario con ese correo.");
        }

        // Un administrador no puede quitarse a sí mismo el rol ADM.
        var idActual = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (idActual == usuario.Id.ToString() && solicitud.Rol != RolUsuario.ADM)
        {
            return BadRequest("No puede cambiar su propio rol de administrador.");
        }

        usuario.Nombre = solicitud.Nombre.Trim();
        usuario.Correo = correo;
        usuario.Rol = solicitud.Rol;

        // Solo se cambia la contraseña si se envía una nueva.
        if (!string.IsNullOrWhiteSpace(solicitud.Contrasena))
        {
            usuario.ContrasenaHash = _hasher.HashPassword(usuario, solicitud.Contrasena);
        }

        await _contexto.SaveChangesAsync();

        return Ok(ADto(usuario));
    }

    /// <summary>
    /// Reactiva un usuario que fue desactivado.
    /// </summary>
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

    /// <summary>
    /// Quita el bloqueo por intentos fallidos de inicio de sesión.
    /// </summary>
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
}