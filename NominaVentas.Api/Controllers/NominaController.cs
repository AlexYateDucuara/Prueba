using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Application.Nomina;

namespace NominaVentas.Api.Controllers;

/// <summary>Liquidación mensual e integración con el sistema de nómina.</summary>
[ApiController]
[Route("api/nomina")]
[Authorize(Roles = Roles.Admin)]
public sealed class NominaController(ILiquidacionService liquidaciones) : ControllerBase
{
    [HttpGet("periodos")]
    public Task<IReadOnlyList<PeriodoResponse>> Periodos(CancellationToken ct) => liquidaciones.ListarPeriodosAsync(ct);

    /// <summary>Resumen por vendedor. Si el mes está abierto es una vista previa calculada en vivo.</summary>
    [HttpGet("{anio:int}/{mes:int}")]
    public Task<ResumenNominaResponse> Resumen(int anio, int mes, CancellationToken ct) =>
        liquidaciones.ObtenerResumenAsync(anio, mes, ct);

    /// <summary>Cierra el mes (guarda las liquidaciones) y lo envía a nómina.</summary>
    [HttpPost("{anio:int}/{mes:int}/cerrar")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ResumenNominaResponse> Cerrar(int anio, int mes, CancellationToken ct) =>
        liquidaciones.CerrarMesAsync(anio, mes, ct);

    /// <summary>Reintenta el envío a nómina de un mes cerrado.</summary>
    [HttpPost("{anio:int}/{mes:int}/integrar")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ResumenNominaResponse> Integrar(int anio, int mes, CancellationToken ct) =>
        liquidaciones.IntegrarAsync(anio, mes, ct);

    [HttpGet("{anio:int}/{mes:int}/csv")]
    public async Task<IActionResult> DescargarCsv(int anio, int mes, CancellationToken ct)
    {
        var resumen = await liquidaciones.ObtenerResumenAsync(anio, mes, ct);
        return File(NominaCsv.Generar(resumen), "text/csv; charset=utf-8", NominaCsv.NombreArchivo(anio, mes));
    }
}
