using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Controlador del catálogo de productos que se pueden fabricar con material reciclado.
/// Ofrece las operaciones de consulta, registro, actualización y baja lógica.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    // Contexto de base de datos, inyectado por el contenedor de dependencias.
    private readonly EcoTransformDbContext _contexto;

    public ProductosController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Lista los productos. Opcionalmente se filtra por ruta
    /// (1 = plástico, 2 = caucho, 3 = orgánico).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Producto>>> Listar([FromQuery] RutaMaterial? ruta)
    {
        var consulta = _contexto.Productos.AsNoTracking();

        // Si se indica una ruta, solo se devuelven los productos de esa ruta.
        if (ruta.HasValue)
        {
            consulta = consulta.Where(p => p.Ruta == ruta.Value);
        }

        var productos = await consulta
            .OrderBy(p => p.Ruta)
            .ThenBy(p => p.Nombre)
            .ToListAsync();

        return Ok(productos);
    }

    /// <summary>
    /// Consulta un producto por su identificador.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Producto>> ObtenerPorId(int id)
    {
        var producto = await _contexto.Productos.FindAsync(id);

        if (producto is null)
        {
            return NotFound();
        }

        return Ok(producto);
    }

    /// <summary>
    /// Registra un nuevo producto en el catálogo.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Producto>> Crear(Producto producto)
    {
        // Valida los datos obligatorios y el peso de la unidad.
        var error = ValidarDatos(producto);

        if (error is not null)
        {
            return BadRequest(error);
        }

        // Verifica que el nombre no esté repetido.
        var existe = await _contexto.Productos.AnyAsync(p => p.Nombre == producto.Nombre);

        if (existe)
        {
            return Conflict("Ya existe un producto con ese nombre.");
        }

        // El identificador lo asigna la base de datos.
        producto.Id = 0;

        _contexto.Productos.Add(producto);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = producto.Id }, producto);
    }

    /// <summary>
    /// Actualiza los datos de un producto existente.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, Producto datos)
    {
        var producto = await _contexto.Productos.FindAsync(id);

        if (producto is null)
        {
            return NotFound();
        }

        // Valida los datos obligatorios y el peso de la unidad.
        var error = ValidarDatos(datos);

        if (error is not null)
        {
            return BadRequest(error);
        }

        // Verifica que el nombre no pertenezca a otro producto.
        var repetido = await _contexto.Productos
            .AnyAsync(p => p.Nombre == datos.Nombre && p.Id != id);

        if (repetido)
        {
            return Conflict("Ya existe otro producto con ese nombre.");
        }

        // Se copian solo los campos editables.
        producto.Nombre = datos.Nombre;
        producto.Ruta = datos.Ruta;
        producto.Categoria = datos.Categoria;
        producto.Unidad = datos.Unidad;
        producto.PesoUnitarioKg = datos.PesoUnitarioKg;
        producto.Descripcion = datos.Descripcion;
        producto.Activo = datos.Activo;

        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Desactiva un producto (baja lógica: el registro no se elimina).
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var producto = await _contexto.Productos.FindAsync(id);

        if (producto is null)
        {
            return NotFound();
        }

        producto.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Valida los datos de un producto. Devuelve el mensaje de error
    /// o null cuando los datos son correctos.
    /// </summary>
    private static string? ValidarDatos(Producto producto)
    {
        if (string.IsNullOrWhiteSpace(producto.Nombre))
        {
            return "El nombre del producto es obligatorio.";
        }

        if (string.IsNullOrWhiteSpace(producto.Categoria))
        {
            return "La categoría del producto es obligatoria.";
        }

        if (string.IsNullOrWhiteSpace(producto.Unidad))
        {
            return "La unidad del producto es obligatoria.";
        }

        if (producto.PesoUnitarioKg <= 0)
        {
            return "El peso unitario debe ser mayor a 0.";
        }

        return null;
    }
}