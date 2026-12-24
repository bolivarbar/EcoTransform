using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>
/// Datos que se envían para registrar la recepción de un lote.
/// El código, la fecha, el estado y el usuario que registra los asigna el sistema.
/// Las observaciones admiten 800 caracteres para dejar espacio al resultado de la clasificación.
/// </summary>
public record CrearLoteSolicitud(
    int ProveedorId,
    int TipoMaterialId,
    decimal PesoKg,
    decimal PurezaMedida,
    decimal ContaminacionMedida,
    [StringLength(800, ErrorMessage = "Las observaciones admiten máximo 800 caracteres.")]
    string? Observaciones);

/// <summary>
/// Datos que se pueden modificar de un lote que aún no fue clasificado.
/// </summary>
public record EditarLoteSolicitud(
    int ProveedorId,
    int TipoMaterialId,
    decimal PesoKg,
    decimal PurezaMedida,
    decimal ContaminacionMedida,
    [StringLength(800, ErrorMessage = "Las observaciones admiten máximo 800 caracteres.")]
    string? Observaciones);

/// <summary>
/// Recepción y clasificación de lotes (módulos 02 y 03).
/// Consulta: ADM, REC, ING y GES. Registro y clasificación: solo ADM y REC.
/// Sin token responde 401; con un rol no permitido, 403.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADM,REC,ING,GES")]
public class LotesController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;

    /// <summary>
    /// Recibe el contexto de base de datos mediante inyección de dependencias.
    /// </summary>
    public LotesController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Lista los lotes. Opcionalmente se filtra por estado
    /// (1 = recibido, 2 = aceptado, 3 = rechazado).
    /// </summary>
    /// <param name="estado">Estado por el que se filtra (opcional).</param>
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

    /// <summary>
    /// Consulta un lote por su Id.
    /// </summary>
    /// <param name="id">Identificador del lote.</param>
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

    /// <summary>
    /// Registra la recepción de un lote (solo ADM y REC).
    /// Queda en estado "Recibido", pendiente de clasificar, y guarda qué usuario lo registró.
    /// </summary>
    /// <param name="solicitud">Datos de la recepción del lote.</param>
    [HttpPost]
    [Authorize(Roles = "ADM,REC")]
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
            Observaciones = solicitud.Observaciones,
            RegistradoPorId = UsuarioActualId()
        };

        _contexto.Lotes.Add(lote);
        await _contexto.SaveChangesAsync();

        return CreatedAtAction(nameof(ObtenerPorId), new { id = lote.Id }, lote);
    }

    /// <summary>
    /// Clasifica un lote (solo ADM y REC): lo acepta o lo rechaza según los criterios
    /// de pureza y contaminación de su tipo de material.
    /// Si queda aceptado, ingresa al inventario con su peso.
    /// </summary>
    /// <param name="id">Identificador del lote a clasificar.</param>
    [HttpPost("{id:int}/clasificar")]
    [Authorize(Roles = "ADM,REC")]
    public async Task<ActionResult<Lote>> Clasificar(int id)
    {
        var lote = await _contexto.Lotes
            .Include(l => l.TipoMaterial)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lote is null)
        {
            return NotFound();
        }

        // Un lote desactivado no puede ingresar al inventario.
        if (!lote.Activo)
        {
            return Conflict("El lote está desactivado. Reactívelo para clasificarlo.");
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

        // Solo los lotes aceptados ingresan al inventario.
        if (lote.Estado == EstadoLote.Aceptado)
        {
            var entrada = await _contexto.TiposMovimiento
                .FirstOrDefaultAsync(t => t.Codigo == "ENTRADA");
            var almacen = await _contexto.Almacenes
                .OrderBy(a => a.Id)
                .FirstOrDefaultAsync(a => a.Activo);

            if (entrada is null || almacen is null)
            {
                return Conflict("Falta configurar el inventario (tipo ENTRADA o bodega).");
            }

            _contexto.MovimientosInventario.Add(new MovimientoInventario
            {
                LoteId = lote.Id,
                AlmacenId = almacen.Id,
                TipoMovimientoId = entrada.Id,
                CantidadKg = lote.PesoKg,
                RegistradoPorId = UsuarioActualId(),
                Observaciones = "Entrada por lote aceptado."
            });

            _contexto.ExistenciasLote.Add(new ExistenciaLote
            {
                LoteId = lote.Id,
                AlmacenId = almacen.Id,
                CantidadKg = lote.PesoKg
            });
        }

        // Un solo guardado: estado, movimiento y saldo se graban juntos o ninguno.
        await _contexto.SaveChangesAsync();

        return Ok(lote);
    }

    /// <summary>
    /// Edita un lote (solo ADM y REC). Solo se permite mientras está en estado "Recibido",
    /// es decir, antes de clasificarlo.
    /// </summary>
    /// <param name="id">Identificador del lote a editar.</param>
    /// <param name="solicitud">Nuevos datos del lote.</param>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "ADM,REC")]
    public async Task<ActionResult<Lote>> Editar(int id, EditarLoteSolicitud solicitud)
    {
        var lote = await _contexto.Lotes.FindAsync(id);

        if (lote is null)
        {
            return NotFound();
        }

        if (!lote.Activo)
        {
            return Conflict("El lote está desactivado. Reactívelo para editarlo.");
        }

        // Un lote ya clasificado no se puede modificar.
        if (lote.Estado != EstadoLote.Recibido)
        {
            return Conflict("Solo se pueden editar lotes que aún no fueron clasificados.");
        }

        if (solicitud.PesoKg <= 0)
        {
            return BadRequest("El peso del lote debe ser mayor a 0.");
        }

        if (solicitud.PurezaMedida < 0 || solicitud.PurezaMedida > 100 ||
            solicitud.ContaminacionMedida < 0 || solicitud.ContaminacionMedida > 100)
        {
            return BadRequest("La pureza y la contaminación deben estar entre 0 y 100.");
        }

        var proveedor = await _contexto.Proveedores.FindAsync(solicitud.ProveedorId);

        if (proveedor is null || !proveedor.Activo)
        {
            return BadRequest("El proveedor no existe o está inactivo.");
        }

        var tipo = await _contexto.TiposMaterial.FindAsync(solicitud.TipoMaterialId);

        if (tipo is null || !tipo.Activo)
        {
            return BadRequest("El tipo de material no existe o está inactivo.");
        }

        lote.ProveedorId = solicitud.ProveedorId;
        lote.TipoMaterialId = solicitud.TipoMaterialId;
        lote.PesoKg = solicitud.PesoKg;
        lote.PurezaMedida = solicitud.PurezaMedida;
        lote.ContaminacionMedida = solicitud.ContaminacionMedida;
        lote.Observaciones = solicitud.Observaciones;

        await _contexto.SaveChangesAsync();

        return Ok(lote);
    }

    /// <summary>
    /// Desactiva un lote (baja lógica, solo ADM y REC). El lote no se elimina de la base.
    /// </summary>
    /// <param name="id">Identificador del lote a desactivar.</param>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "ADM,REC")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var lote = await _contexto.Lotes.FindAsync(id);

        if (lote is null)
        {
            return NotFound();
        }

        lote.Activo = false;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Reactiva un lote que fue desactivado (solo ADM y REC).
    /// </summary>
    /// <param name="id">Identificador del lote a reactivar.</param>
    [HttpPut("{id:int}/reactivar")]
    [Authorize(Roles = "ADM,REC")]
    public async Task<IActionResult> Reactivar(int id)
    {
        var lote = await _contexto.Lotes.FindAsync(id);

        if (lote is null)
        {
            return NotFound();
        }

        lote.Activo = true;
        await _contexto.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Id del usuario que inició sesión, tomado del token JWT.
    /// </summary>
    private int? UsuarioActualId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;
    }
}