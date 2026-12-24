using EcoTransform.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTransform.Api.Controllers;

/// <summary>Saldo de un lote en una bodega.</summary>
public record ExistenciaRespuesta(
    int LoteId,
    string Codigo,
    string Material,
    int AlmacenId,
    string Almacen,
    decimal ExistenciaKg,
    decimal ReservadoKg,
    decimal DisponibleKg);

/// <summary>
/// Inventario de materiales (módulo 04).
/// Consulta: ADM, REC, ING y GES.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ADM,REC,ING,GES")]
public class InventarioController : ControllerBase
{
    private readonly EcoTransformDbContext _contexto;

    public InventarioController(EcoTransformDbContext contexto)
    {
        _contexto = contexto;
    }

    /// <summary>Lista la existencia, lo reservado y lo disponible de cada lote.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExistenciaRespuesta>>> Listar()
    {
        var existencias = await _contexto.ExistenciasLote
            .AsNoTracking()
            .OrderBy(e => e.Lote!.Codigo)
            .Select(e => new
            {
                e.LoteId,
                e.Lote!.Codigo,
                Material = e.Lote.TipoMaterial!.Nombre,
                e.AlmacenId,
                Almacen = e.Almacen!.Nombre,
                e.CantidadKg
            })
            .ToListAsync();

        // Movimientos que cambian lo reservado.
        var reservas = await _contexto.MovimientosInventario
            .AsNoTracking()
            .Where(m => m.TipoMovimiento!.Codigo == "RESERVA"
                     || m.TipoMovimiento!.Codigo == "LIBERACION")
            .Select(m => new { m.LoteId, m.AlmacenId, m.CantidadKg, m.TipoMovimiento!.Codigo })
            .ToListAsync();

        var respuesta = existencias.Select(e =>
        {
            // Reservado = reservas - liberaciones.
            var reservado = reservas
                .Where(r => r.LoteId == e.LoteId && r.AlmacenId == e.AlmacenId)
                .Sum(r => r.Codigo == "RESERVA" ? r.CantidadKg : -r.CantidadKg);

            return new ExistenciaRespuesta(
                e.LoteId, e.Codigo, e.Material, e.AlmacenId, e.Almacen,
                e.CantidadKg, reservado, e.CantidadKg - reservado);
        });

        return Ok(respuesta);
    }
}