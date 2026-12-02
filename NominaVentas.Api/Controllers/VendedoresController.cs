using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Vendedores;

namespace NominaVentas.Api.Controllers;

[ApiController]
[Route("api/vendedores")]
[Authorize(Roles = Roles.Admin)]
public sealed class VendedoresController(IVendedorService vendedores) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<VendedorResponse>> Listar(CancellationToken ct) => vendedores.ListarAsync(ct);

    [HttpPost]
    [ProducesResponseType<VendedorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CrearVendedorRequest request, CancellationToken ct)
    {
        var vendedor = await vendedores.CrearAsync(request, ct);
        return Created($"/api/vendedores/{vendedor.Id}", vendedor);
    }

    [HttpPatch("{id:int}/estado")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoRequest request, CancellationToken ct)
    {
        await vendedores.CambiarEstadoAsync(id, request.Activo, ct);
        return NoContent();
    }

    [HttpPut("{id:int}/clave")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CambiarClave(int id, CambiarClaveRequest request, CancellationToken ct)
    {
        await vendedores.CambiarClaveAsync(id, request.Clave, ct);
        return NoContent();
    }
}
