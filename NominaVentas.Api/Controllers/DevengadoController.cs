using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaVentas.Api.Api.Extensiones;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;

namespace NominaVentas.Api.Controllers;

/// <summary>El vendedor consulta en línea cuánto lleva devengado.</summary>
[ApiController]
[Route("api/devengado")]
[Authorize(Roles = Roles.Vendedor)]
public sealed class DevengadoController(ILiquidacionService liquidaciones, IReloj reloj) : ControllerBase
{
    [HttpGet]
    public async Task<DevengadoResponse> Obtener(int? anio, int? mes, CancellationToken ct)
    {
        var hoy = reloj.Hoy();
        return await liquidaciones.ObtenerDevengadoAsync(User.ObtenerVendedorId(), anio ?? hoy.Year, mes ?? hoy.Month, ct);
    }
}
