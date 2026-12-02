using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaVentas.Api.Api.Extensiones;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Ventas;

namespace NominaVentas.Api.Controllers;

/// <summary>El vendedor autenticado reporta y consulta sus propias ventas.</summary>
[ApiController]
[Route("api/ventas")]
[Authorize(Roles = Roles.Vendedor)]
public sealed class VentasController(IVentaService ventas, IReloj reloj) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<VentaResponse>> Listar(int? anio, int? mes, CancellationToken ct)
    {
        var hoy = reloj.Hoy();
        return await ventas.ListarAsync(User.ObtenerVendedorId(), anio ?? hoy.Year, mes ?? hoy.Month, ct);
    }

    [HttpPost]
    [ProducesResponseType<VentaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(RegistrarVentaRequest request, CancellationToken ct)
    {
        var venta = await ventas.RegistrarAsync(User.ObtenerVendedorId(), request, ct);
        return Created($"/api/ventas/{venta.Id}", venta);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        await ventas.EliminarAsync(User.ObtenerVendedorId(), id, ct);
        return NoContent();
    }
}
