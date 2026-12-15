using System.ComponentModel.DataAnnotations;
using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using EcoTransform.Api.Services;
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
    /// Registra un nuevo proveedor. Sus datos únicos no pueden repetirse.
    /// </summary>
    /// <param name="proveedor">Datos del proveedor a registrar.</param>
    [HttpPost]
    public async Task<ActionResult<Proveedor>> Crear(Proveedor proveedor)
    {
        Normalizar(proveedor);

        // Valida la identificación (cédula o RUC) y el correo antes de consultar la base.
        var error = Validar(proveedor);

        if (error is not null)
        {
            return BadRequest(error);
        }

        // Verifica que nombre, identificación, teléfono y correo no estén repetidos.
        var conflicto = await BuscarDuplicadoAsync(proveedor);

        if (conflicto is not null)
        {
            return Conflict(conflicto);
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

        Normalizar(datos);

        var error = Validar(datos);

        if (error is not null)
        {
            return BadRequest(error);
        }

        // Verifica que los datos únicos no pertenezcan a otro proveedor.
        var conflicto = await BuscarDuplicadoAsync(datos, id);

        if (conflicto is not null)
        {
            return Conflict(conflicto);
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

    /// <summary>
    /// Recorta espacios y convierte en nulo los campos opcionales vacíos.
    /// </summary>
    private static void Normalizar(Proveedor datos)
    {
        datos.Nombre = datos.Nombre.Trim();
        datos.Identificacion = datos.Identificacion.Trim();
        datos.Telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        datos.Direccion = string.IsNullOrWhiteSpace(datos.Direccion) ? null : datos.Direccion.Trim();
    }

    /// <summary>
    /// Verifica que nombre, identificación, teléfono y correo no pertenezcan a otro proveedor.
    /// </summary>
    private async Task<string?> BuscarDuplicadoAsync(Proveedor datos, int? excluirId = null)
    {
        var consulta = _contexto.Proveedores.AsNoTracking();

        if (excluirId is int id)
        {
            consulta = consulta.Where(p => p.Id != id);
        }

        if (await consulta.AnyAsync(p => p.Identificacion == datos.Identificacion))
        {
            return "Ya existe un proveedor con esa identificación.";
        }

        var nombre = datos.Nombre.ToLower();
        if (await consulta.AnyAsync(p => p.Nombre.ToLower() == nombre))
        {
            return "Ya existe un proveedor con ese nombre.";
        }

        if (datos.Telefono is not null
            && await consulta.AnyAsync(p => p.Telefono == datos.Telefono))
        {
            return "Ya existe un proveedor con ese teléfono.";
        }

        if (datos.Correo is not null)
        {
            var correo = datos.Correo.ToLower();
            if (await consulta.AnyAsync(p => p.Correo != null && p.Correo.ToLower() == correo))
            {
                return "Ya existe un proveedor con ese correo.";
            }
        }

        return null;
    }

    /// <summary>
    /// Devuelve el mensaje de error de los datos, o null si son correctos.
    /// </summary>
    private static string? Validar(Proveedor proveedor)
    {
        if (!Validaciones.EsCedulaValida(proveedor.Identificacion)
            && !Validaciones.EsRucValido(proveedor.Identificacion))
        {
            return "La cédula o el RUC ecuatoriano no es válido.";
        }

        // El correo solo se revisa cuando se escribe uno.
        if (!string.IsNullOrWhiteSpace(proveedor.Correo)
            && !new EmailAddressAttribute().IsValid(proveedor.Correo))
        {
            return "El correo no es válido.";
        }

        return null;
    }
}