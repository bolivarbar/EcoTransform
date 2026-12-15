using System.ComponentModel.DataAnnotations;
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
    /// Registra un nuevo proveedor. La cédula debe ser válida y no repetirse.
    /// </summary>
    /// <param name="proveedor">Datos del proveedor a registrar.</param>
    [HttpPost]
    public async Task<ActionResult<Proveedor>> Crear(Proveedor proveedor)
    {
        // Valida la cédula y el correo antes de consultar la base.
        var error = Validar(proveedor);

        if (error is not null)
        {
            return BadRequest(error);
        }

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

        var error = Validar(datos);

        if (error is not null)
        {
            return BadRequest(error);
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

    /// <summary>
    /// Devuelve el mensaje de error de los datos, o null si son correctos.
    /// </summary>
    private static string? Validar(Proveedor proveedor)
    {
        if (!EsCedulaValida(proveedor.Identificacion))
        {
            return "La cédula ecuatoriana no es válida.";
        }

        // El correo solo se revisa cuando se escribe uno.
        if (!string.IsNullOrWhiteSpace(proveedor.Correo)
            && !new EmailAddressAttribute().IsValid(proveedor.Correo))
        {
            return "El correo no es válido.";
        }

        return null;
    }

    /// <summary>
    /// Comprueba una cédula ecuatoriana con su dígito verificador (módulo 10).
    /// </summary>
    private static bool EsCedulaValida(string? cedula)
    {
        // Deben ser exactamente 10 números.
        if (cedula is null || cedula.Length != 10 || !cedula.All(char.IsAsciiDigit))
        {
            return false;
        }

        // Provincia: 01 a 24, o 30 (registrados en el exterior).
        var provincia = int.Parse(cedula[..2]);

        if ((provincia < 1 || provincia > 24) && provincia != 30)
        {
            return false;
        }

        // El tercer dígito de una persona natural es menor que 6.
        if (cedula[2] - '0' >= 6)
        {
            return false;
        }

        // Los primeros 9 dígitos se multiplican por 2 y 1 alternadamente.
        var suma = 0;

        for (var i = 0; i < 9; i++)
        {
            var valor = (cedula[i] - '0') * (i % 2 == 0 ? 2 : 1);
            suma += valor > 9 ? valor - 9 : valor;
        }

        var verificador = (10 - suma % 10) % 10;

        return verificador == cedula[9] - '0';
    }
}