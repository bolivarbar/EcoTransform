using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using EcoTransform.Api.Data;
using EcoTransform.Api.Entities;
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
/// Datos de un movimiento. Tipo: SALIDA, RESERVA, LIBERACION o PERDIDA.
/// ReservaId se usa para liberar una reserva o para sacar material ya reservado.
/// </summary>
public record MovimientoSolicitud(
    int LoteId,
    int AlmacenId,
    string Tipo,
    decimal CantidadKg,
    int? ReservaId,
    [StringLength(200, ErrorMessage = "Las observaciones admiten máximo 200 caracteres.")]
    string? Observaciones);

/// <summary>
/// Inventario de materiales (módulo 04).
/// Consulta: ADM, REC, ING y GES. Movimientos: solo ADM y REC.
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

    /// <summary>
    /// Registra una salida, reserva, liberación o pérdida (solo ADM y REC).
    /// Las entradas se crean solas al aceptar un lote.
    /// </summary>
    [HttpPost("movimientos")]
    [Authorize(Roles = "ADM,REC")]
    public async Task<IActionResult> Registrar(MovimientoSolicitud solicitud)
    {
        var codigo = solicitud.Tipo?.Trim().ToUpper() ?? string.Empty;

        if (codigo is not ("SALIDA" or "RESERVA" or "LIBERACION" or "PERDIDA"))
        {
            return BadRequest("El tipo debe ser SALIDA, RESERVA, LIBERACION o PERDIDA.");
        }

        if (solicitud.CantidadKg <= 0)
        {
            return BadRequest("La cantidad debe ser mayor a 0.");
        }

        // Evita que dos movimientos simultáneos gasten el mismo material.
        await using var transaccion = await _contexto.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        var existencia = await _contexto.ExistenciasLote
            .Include(e => e.Lote)
            .FirstOrDefaultAsync(e => e.LoteId == solicitud.LoteId
                                   && e.AlmacenId == solicitud.AlmacenId);

        if (existencia is null)
        {
            return BadRequest("El lote no tiene existencias en esa bodega.");
        }

        if (!existencia.Lote!.Activo && codigo is "SALIDA" or "RESERVA")
        {
            return Conflict("El lote está desactivado.");
        }

        var movimientos = await _contexto.MovimientosInventario
            .Include(m => m.TipoMovimiento)
            .Where(m => m.LoteId == solicitud.LoteId && m.AlmacenId == solicitud.AlmacenId)
            .ToListAsync();

        var reservado = movimientos.Where(m => m.TipoMovimiento!.Codigo == "RESERVA").Sum(m => m.CantidadKg)
                      - movimientos.Where(m => m.TipoMovimiento!.Codigo == "LIBERACION").Sum(m => m.CantidadKg);
        var disponible = existencia.CantidadKg - reservado;

        // Liberar o sacar lo reservado: se controla contra lo pendiente de esa reserva.
        var usaReserva = codigo == "LIBERACION" || (codigo == "SALIDA" && solicitud.ReservaId.HasValue);

        if (usaReserva)
        {
            var reserva = movimientos.FirstOrDefault(m => m.Id == solicitud.ReservaId
                                                       && m.TipoMovimiento!.Codigo == "RESERVA");

            if (reserva is null)
            {
                return BadRequest("Indique una reserva válida de este lote.");
            }

            var liberado = movimientos
                .Where(m => m.TipoMovimiento!.Codigo == "LIBERACION"
                         && m.Referencia == reserva.Id.ToString())
                .Sum(m => m.CantidadKg);
            var pendiente = reserva.CantidadKg - liberado;

            if (solicitud.CantidadKg > pendiente)
            {
                return Conflict($"La reserva solo tiene {pendiente} kg pendientes.");
            }
        }
        else if (solicitud.CantidadKg > disponible)
        {
            return Conflict($"Solo hay {disponible} kg disponibles.");
        }

        var tipos = await _contexto.TiposMovimiento.ToDictionaryAsync(t => t.Codigo, t => t.Id);
        var usuarioId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : (int?)null;

        // Crea un movimiento con los datos de la solicitud.
        MovimientoInventario Nuevo(string tipo, string? referencia) => new()
        {
            LoteId = solicitud.LoteId,
            AlmacenId = solicitud.AlmacenId,
            TipoMovimientoId = tipos[tipo],
            CantidadKg = solicitud.CantidadKg,
            RegistradoPorId = usuarioId,
            Referencia = referencia,
            Observaciones = solicitud.Observaciones
        };

        // Sacar lo reservado primero libera la reserva y luego registra la salida.
        if (codigo == "SALIDA" && usaReserva)
        {
            _contexto.MovimientosInventario.Add(Nuevo("LIBERACION", solicitud.ReservaId.ToString()));
        }

        var movimiento = Nuevo(codigo, codigo == "LIBERACION" ? solicitud.ReservaId.ToString() : null);
        _contexto.MovimientosInventario.Add(movimiento);

        // Solo las salidas y pérdidas cambian el saldo físico.
        if (codigo is "SALIDA" or "PERDIDA")
        {
            existencia.CantidadKg -= solicitud.CantidadKg;
            existencia.FechaActualizacion = DateTime.UtcNow;
        }

        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        return Ok(new { movimiento.Id, mensaje = "Movimiento registrado." });
    }
}