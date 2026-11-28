using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Datos que se envían para registrar la recepción de un lote.
/// El código, la fecha y el estado los asigna el sistema.
/// </summary>
public record CrearLoteSolicitud(
    int ProveedorId,
    int TipoMaterialId,
    decimal PesoKg,
    decimal PurezaMedida,
    decimal ContaminacionMedida,
    string? Observaciones);

[ApiController]
[Route("api/[controller]")]
public class LotesController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;

    public LotesController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    // Lista los lotes. Opcionalmente se filtra por estado (1 = recibido, 2 = aceptado, 3 = rechazado).
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Lote>>> Listar([FromQuery] EstadoLote? estado)
    {
        var consulta = _contexto.Lotes
            .AsNoTracking()
            .Include(l => l.Proveedor)
            .Include(l => l.TipoMaterial)
            .AsQueryable();

        if (estado.HasValue)
        {
            consulta = consulta.Where(l => l.Estado == estado.Value);
        }

        var lotes = await consulta.OrderByDescending(l => l.FechaRecepcion).ToListAsync();

        return Ok(lotes);
    }

    // Consulta un lote por su Id.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Lote>> ObtenerPorId(int id)
    {
        var lote = await _contexto.Lotes
            .AsNoTracking()
            .Include(l => l.Proveedor)
            .Include(l => l.TipoMaterial)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lote is null)
        {
            return NotFound();
        }

        return Ok(lote);
    }

    // Registra la recepción de un lote. Queda en estado "Recibido", pendiente de clasificar.
    [HttpPost]
    public async Task<ActionResult<Lote>> Crear(CrearLoteSolicitud solicitud)
    {
        if (solicitud.PesoKg <= 0)
        {
            return BadRequest("El peso del lote debe ser mayor a 0.");
        }

        if (solicitud.PurezaMedida < 0 || solicitud.PurezaMedida > 100 ||
            solicitud.ContaminacionMedida < 0 || solicitud.ContaminacionMedida > 100)
        {
            return BadRequest("La pureza y la contaminación deben estar entre 0 y 100.");
        }

        // El proveedor debe existir y estar activo.
        var proveedor = await _contexto.Proveedores.FindAsync(solicitud.ProveedorId);

        if (proveedor is null || !proveedor.Activo)
        {
            return BadRequest("El proveedor no existe o está inactivo.");
        }

        // El tipo de material debe existir y estar activo en el catálogo.
        var tipo = await _contexto.TiposMaterial.FindAsync(solicitud.TipoMaterialId);

        if (tipo is null || !tipo.Activo)
        {
            return BadRequest("El tipo de material no existe o está inactivo.");
        }

        // Genera el código del lote con el formato LOT-AAAA-NNNN.
        var anio = DateTime.UtcNow.Year;
        var consecutivo = await _contexto.Lotes.CountAsync(l => l.FechaRecepcion.Year == anio) + 1;

        var lote = new Lote
        {
            Codigo = $"LOT-{anio}-{consecutivo:D4}",
            ProveedorId = solicitud.ProveedorId,
            TipoMaterialId = solicitud.TipoMaterialId,
            FechaRecepcion = DateTime.UtcNow,
            PesoKg = solicitud.PesoKg,
            PurezaMedida = solicitud.PurezaMedida,
            ContaminacionMedida = solicitud.ContaminacionMedida,
            Estado = EstadoLote.Recibido,
            Observaciones = solicitud.Observaciones
        };

        _contexto.Lotes.Add(lote);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = lote.Id }, lote);
    }

    // Clasifica un lote: lo acepta o lo rechaza según los criterios de su tipo de material.
    [HttpPost("{id:int}/clasificar")]
    public async Task<ActionResult<Lote>> Clasificar(int id)
    {
        var lote = await _contexto.Lotes
            .Include(l => l.TipoMaterial)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lote is null)
        {
            return NotFound();
        }

        // Solo se pueden clasificar lotes que aún están en estado "Recibido".
        if (lote.Estado != EstadoLote.Recibido)
        {
            return Conflict("El lote ya fue clasificado.");
        }

        var tipo = lote.TipoMaterial!;
        var motivos = new List<string>();

        if (lote.PurezaMedida < tipo.PurezaMinima)
        {
            motivos.Add($"Pureza {lote.PurezaMedida}% menor al mínimo de {tipo.PurezaMinima}%.");
        }

        if (lote.ContaminacionMedida > tipo.ContaminacionMaxima)
        {
            motivos.Add($"Contaminación {lote.ContaminacionMedida}% mayor al máximo de {tipo.ContaminacionMaxima}%.");
        }

        if (motivos.Count == 0)
        {
            lote.Estado = EstadoLote.Aceptado;
            motivos.Add("Cumple los criterios de pureza y contaminación.");
        }
        else
        {
            lote.Estado = EstadoLote.Rechazado;
        }

        // Se agrega el resultado de la clasificación a las observaciones del lote.
        var resultado = string.Join(" ", motivos);
        lote.Observaciones = string.IsNullOrWhiteSpace(lote.Observaciones)
            ? resultado
            : $"{lote.Observaciones} | {resultado}";

        await _contexto.SaveChangesAsync();

        return Ok(lote);
    }
}