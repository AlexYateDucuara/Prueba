using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Api.Application.Ventas;

public interface IVentaService
{
    Task<IReadOnlyList<VentaResponse>> ListarAsync(int vendedorId, int anio, int mes, CancellationToken ct);
    Task<VentaResponse> RegistrarAsync(int vendedorId, RegistrarVentaRequest request, CancellationToken ct);
    Task EliminarAsync(int vendedorId, int ventaId, CancellationToken ct);
}

public sealed class VentaService(AppDbContext db, IReloj reloj) : IVentaService
{
    public const decimal ValorMaximo = 99_999_999_999m;

    public async Task<IReadOnlyList<VentaResponse>> ListarAsync(int vendedorId, int anio, int mes, CancellationToken ct)
    {
        Periodo.Validar(anio, mes);
        var (inicio, fin) = Periodo.RangoMes(anio, mes);

        return await db.Ventas
            .AsNoTracking()
            .Where(v => v.VendedorId == vendedorId && v.Fecha >= inicio && v.Fecha <= fin)
            .OrderByDescending(v => v.Fecha).ThenByDescending(v => v.Id)
            .Select(v => new VentaResponse(v.Id, v.Fecha, v.Valor, v.FechaRegistro))
            .ToListAsync(ct);
    }

    public async Task<VentaResponse> RegistrarAsync(int vendedorId, RegistrarVentaRequest request, CancellationToken ct)
    {
        if (request.Valor <= 0)
            throw new ValidacionException("El valor de la venta debe ser mayor a cero.");
        if (request.Valor > ValorMaximo)
            throw new ValidacionException("El valor de la venta supera el máximo permitido.");
        if (decimal.Round(request.Valor, 2) != request.Valor)
            throw new ValidacionException("El valor admite máximo dos decimales.");
        if (request.Fecha > reloj.Hoy())
            throw new ValidacionException("No se pueden registrar ventas con fecha futura.");

        await ValidarMesAbiertoAsync(request.Fecha, ct);

        var venta = new Venta { VendedorId = vendedorId, Fecha = request.Fecha, Valor = request.Valor };
        db.Ventas.Add(venta);
        await db.SaveChangesAsync(ct);

        return new VentaResponse(venta.Id, venta.Fecha, venta.Valor, venta.FechaRegistro);
    }

    public async Task EliminarAsync(int vendedorId, int ventaId, CancellationToken ct)
    {
        // Se filtra por vendedor: nadie puede borrar ventas de otro
        var venta = await db.Ventas.FirstOrDefaultAsync(v => v.Id == ventaId && v.VendedorId == vendedorId, ct)
            ?? throw new NoEncontradoException("La venta no existe.");

        await ValidarMesAbiertoAsync(venta.Fecha, ct);

        db.Ventas.Remove(venta);
        await db.SaveChangesAsync(ct);
    }

    private async Task ValidarMesAbiertoAsync(DateOnly fecha, CancellationToken ct)
    {
        var cerrado = await db.PeriodosNomina.AnyAsync(p => p.Anio == fecha.Year && p.Mes == fecha.Month, ct);
        if (cerrado)
            throw new ConflictoException($"El mes {fecha.Month:00}/{fecha.Year} ya fue liquidado y no admite cambios.");
    }
}
