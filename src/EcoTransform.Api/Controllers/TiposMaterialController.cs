using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Catálogo de tipos de material y sus criterios de pureza y contaminación (módulo 03).
/// Lectura: cualquier usuario autenticado (REC la necesita para clasificar lotes).
/// Escritura: solo ADM, ING y GES. Sin token responde 401; con rol no permitido, 403.
/// </summary>
[ApiController]
[Route("api/tipos-material")]
[Authorize]
public class TiposMaterialController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;

    /// <summary>
    /// Recibe el contexto de base de datos mediante inyección de dependencias.
    /// </summary>
    public TiposMaterialController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Lista los tipos de material. Opcionalmente se filtra por ruta
    /// (1 = plástico, 2 = caucho, 3 = orgánico).
    /// </summary>
    /// <param name="ruta">Ruta de material por la que se filtra (opcional).</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TipoMaterial>>> Listar([FromQuery] RutaMaterial? ruta)
    {
        var consulta = _contexto.TiposMaterial.AsNoTracking();

        if (ruta.HasValue)
        {
            consulta = consulta.Where(t => t.Ruta == ruta.Value);
        }

        var tipos = await consulta.OrderBy(t => t.Ruta).ThenBy(t => t.Nombre).ToListAsync();

        return Ok(tipos);
    }

    /// <summary>
    /// Consulta un tipo de material por su Id.
    /// </summary>
    /// <param name="id">Identificador del tipo de material.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TipoMaterial>> ObtenerPorId(int id)
    {
        var tipo = await _contexto.TiposMaterial.FindAsync(id);

        if (tipo is null)
        {
            return NotFound();
        }

        return Ok(tipo);
    }

    /// <summary>
    /// Registra un nuevo tipo de material en el catálogo (solo ADM, ING y GES).
    /// </summary>
    /// <param name="tipo">Datos del tipo de material.</param>
    [HttpPost]
    [Authorize(Roles = "ADM,ING,GES")]
    public async Task<ActionResult<TipoMaterial>> Crear(TipoMaterial tipo)
    {
        // Valida que los porcentajes estén entre 0 y 100.
        if (tipo.PurezaMinima < 0 || tipo.PurezaMinima > 100 ||
            tipo.ContaminacionMaxima < 0 || tipo.ContaminacionMaxima > 100)
        {
            return BadRequest("La pureza y la contaminación deben estar entre 0 y 100.");
        }

        // Verifica que el nombre no esté repetido.
        var existe = await _contexto.TiposMaterial.AnyAsync(t => t.Nombre == tipo.Nombre);

        if (existe)
        {
            return Conflict("Ya existe un tipo de material con ese nombre.");
        }

        // El Id lo asigna la base de datos.
        tipo.Id = 0;

        _contexto.TiposMaterial.Add(tipo);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = tipo.Id }, tipo);
    }

    /// <summary>
    /// Actualiza un tipo de material existente (solo ADM, ING y GES).
    /// </summary>
    /// <param name="id">Identificador del tipo de material a actualizar.</param>
    /// <param name="datos">Nuevos datos del tipo de material.</param>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "ADM,ING,GES")]
    public async Task<IActionResult> Actualizar(int id, TipoMaterial datos)
    {
        var tipo = await _contexto.TiposMaterial.FindAsync(id);

        if (tipo is null)
        {
            return NotFound();
        }

        // Valida que los porcentajes estén entre 0 y 100.
        if (datos.PurezaMinima < 0 || datos.PurezaMinima > 100 ||
            datos.ContaminacionMaxima < 0 || datos.ContaminacionMaxima > 100)
        {
            return BadRequest("La pureza y la contaminación deben estar entre 0 y 100.");
        }

        // Verifica que el nombre no pertenezca a otro tipo de material.
        var repetido = await _contexto.TiposMaterial
            .AnyAsync(t => t.Nombre == datos.Nombre && t.Id != id);

        if (repetido)
        {
            return Conflict("Ya existe otro tipo de material con ese nombre.");
        }

        tipo.Nombre = datos.Nombre;
        tipo.Ruta = datos.Ruta;
        tipo.Descripcion = datos.Descripcion;
        tipo.PurezaMinima = datos.PurezaMinima;
        tipo.ContaminacionMaxima = datos.ContaminacionMaxima;
        tipo.Activo = datos.Activo;

        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Desactiva un tipo de material (baja lógica, no se elimina el registro).
    /// Solo ADM, ING y GES.
    /// </summary>
    /// <param name="id">Identificador del tipo de material a desactivar.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "ADM,ING,GES")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var tipo = await _contexto.TiposMaterial.FindAsync(id);

        if (tipo is null)
        {
            return NotFound();
        }

        tipo.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }
}