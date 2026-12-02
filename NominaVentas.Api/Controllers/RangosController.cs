using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Api.Controllers;

public sealed record RangoResponse(decimal MontoDesde, decimal MontoHasta, decimal Porcentaje);

/// <summary>Tabla de porcentajes, visible para vendedores y administrador.</summary>
[ApiController]
[Route("api/rangos")]
[Authorize]
public sealed class RangosController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<RangoResponse>> Listar(CancellationToken ct)
    {
        var rangos = await db.RangosComision.AsNoTracking()
            .Select(r => new RangoResponse(r.MontoDesde, r.MontoHasta, r.Porcentaje))
            .ToListAsync(ct);
        return rangos.OrderBy(r => r.MontoDesde).ToList();
    }
}
