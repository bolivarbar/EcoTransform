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
        FechaRegistro = u.FechaRegistro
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
}