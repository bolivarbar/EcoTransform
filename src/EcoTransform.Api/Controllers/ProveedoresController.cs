using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Gestión de proveedores de material reciclable (módulo 02).
/// Según el PDF, solo ADM y REC tienen acceso (CRUD). Cualquier otro rol
/// recibe 403 y quien no envíe token recibe 401.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADM,REC")]
public class ProveedoresController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;

    /// <summary>
    /// Recibe el contexto de base de datos mediante inyección de dependencias.
    /// </summary>
    public ProveedoresController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Lista todos los proveedores ordenados por nombre.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Proveedor>>> Listar()
    {
        var proveedores = await _contexto.Proveedores
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        return Ok(proveedores);
    }

    /// <summary>
    /// Consulta un proveedor por su Id.
    /// </summary>
    /// <param name="id">Identificador del proveedor.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Proveedor>> ObtenerPorId(int id)
    {
        var proveedor = await _contexto.Proveedores.FindAsync(id);

        if (proveedor is null)
        {
            return NotFound();
        }

        return Ok(proveedor);
    }

    /// <summary>
    /// Registra un nuevo proveedor. La identificación no puede repetirse.
    /// </summary>
    /// <param name="proveedor">Datos del proveedor a registrar.</param>
    [HttpPost]
    public async Task<ActionResult<Proveedor>> Crear(Proveedor proveedor)
    {
        // Verifica que la identificación no esté repetida.
        var existe = await _contexto.Proveedores
            .AnyAsync(p => p.Identificacion == proveedor.Identificacion);

        if (existe)
        {
            return Conflict("Ya existe un proveedor con esa identificación.");
        }

        // El Id y la fecha de registro los asigna el sistema.
        proveedor.Id = 0;
        proveedor.FechaRegistro = DateTime.UtcNow;

        _contexto.Proveedores.Add(proveedor);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = proveedor.Id }, proveedor);
    }

    /// <summary>
    /// Actualiza los datos de un proveedor existente.
    /// </summary>
    /// <param name="id">Identificador del proveedor a actualizar.</param>
    /// <param name="datos">Nuevos datos del proveedor.</param>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, Proveedor datos)
    {
        var proveedor = await _contexto.Proveedores.FindAsync(id);

        if (proveedor is null)
        {
            return NotFound();
        }

        // Verifica que la identificación no pertenezca a otro proveedor.
        var repetida = await _contexto.Proveedores
            .AnyAsync(p => p.Identificacion == datos.Identificacion && p.Id != id);

        if (repetida)
        {
            return Conflict("Ya existe otro proveedor con esa identificación.");
        }

        proveedor.Nombre = datos.Nombre;
        proveedor.Identificacion = datos.Identificacion;
        proveedor.Telefono = datos.Telefono;
        proveedor.Correo = datos.Correo;
        proveedor.Direccion = datos.Direccion;
        proveedor.Activo = datos.Activo;

        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Desactiva un proveedor (baja lógica, no se elimina el registro).
    /// </summary>
    /// <param name="id">Identificador del proveedor a desactivar.</param>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var proveedor = await _contexto.Proveedores.FindAsync(id);

        if (proveedor is null)
        {
            return NotFound();
        }

        proveedor.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }
}