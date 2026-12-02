using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Nomina;
using NominaVentas.Api.Domain.Calculos;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Api.Application.Liquidaciones;

public interface ILiquidacionService
{
    Task<DevengadoResponse> ObtenerDevengadoAsync(int vendedorId, int anio, int mes, CancellationToken ct);
    Task<ResumenNominaResponse> ObtenerResumenAsync(int anio, int mes, CancellationToken ct);
    Task<IReadOnlyList<PeriodoResponse>> ListarPeriodosAsync(CancellationToken ct);
    Task<ResumenNominaResponse> CerrarMesAsync(int anio, int mes, CancellationToken ct);
    Task<ResumenNominaResponse> IntegrarAsync(int anio, int mes, CancellationToken ct);
    Task ProcesarCierresPendientesAsync(int diasGracia, CancellationToken ct);
}

public sealed class LiquidacionService(
    AppDbContext db,
    IReloj reloj,
    INominaIntegracion integracion,
    ILogger<LiquidacionService> logger) : ILiquidacionService
{
    // Evita que el cierre automático y uno manual se ejecuten al mismo tiempo en este servidor.
    // El índice único (anio, mes) protege además a nivel de base de datos.
    private static readonly SemaphoreSlim CandadoCierre = new(1, 1);

    public async Task<DevengadoResponse> ObtenerDevengadoAsync(int vendedorId, int anio, int mes, CancellationToken ct)
    {
        Periodo.Validar(anio, mes);
        var periodo = await BuscarPeriodoAsync(anio, mes, ct);

        var liquidaciones = periodo is null
            ? await CalcularAsync(anio, mes, vendedorId, ct)
            : await LeerGuardadasAsync(periodo.Id, vendedorId, ct);

        var quincenas = new[] { Quincena.Primera, Quincena.Segunda }
            .Select(q =>
            {
                var (desde, hasta) = Quincena.Rango(anio, mes, q);
                var l = liquidaciones.FirstOrDefault(x => x.Quincena == q) ?? LiquidacionVacia(vendedorId, q);
                return new QuincenaDevengadoDto(q, desde, hasta, l.TotalVentas, l.Porcentaje, AConceptos(l));
            })
            .ToList();

        var hoy = reloj.Hoy();
        int? quincenaActual = hoy.Year == anio && hoy.Month == mes ? Quincena.DeFecha(hoy) : null;

        SiguienteRangoDto? siguiente = null;
        if (periodo is null && quincenaActual is not null)
        {
            var rangos = await db.RangosComision.AsNoTracking().ToListAsync(ct);
            var ventasQuincena = quincenas.First(q => q.Quincena == quincenaActual).TotalVentas;
            var s = CalculadoraSalario.ObtenerSiguienteRango(ventasQuincena, rangos);
            if (s is not null) siguiente = new SiguienteRangoDto(s.Porcentaje, s.Faltante);
        }

        return new DevengadoResponse(
            anio, mes, Estado(periodo), quincenas,
            quincenas.Sum(q => q.TotalVentas),
            Sumar(quincenas.Select(q => q.Devengado)),
            quincenaActual, siguiente);
    }

    public async Task<ResumenNominaResponse> ObtenerResumenAsync(int anio, int mes, CancellationToken ct)
    {
        Periodo.Validar(anio, mes);
        var periodo = await BuscarPeriodoAsync(anio, mes, ct);

        // Mes abierto: vista previa calculada en vivo. Mes cerrado: valores guardados.
        var liquidaciones = periodo is null
            ? await CalcularAsync(anio, mes, null, ct)
            : await LeerGuardadasAsync(periodo.Id, null, ct);

        return await ArmarResumenAsync(anio, mes, periodo, liquidaciones, ct);
    }

    public async Task<IReadOnlyList<PeriodoResponse>> ListarPeriodosAsync(CancellationToken ct)
    {
        var periodos = await db.PeriodosNomina.AsNoTracking()
            .OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes)
            .ToListAsync(ct);

        return periodos
            .Select(p => new PeriodoResponse(p.Anio, p.Mes, Estado(p), p.FechaCierre, p.FechaIntegracion, p.ReferenciaIntegracion))
            .ToList();
    }

    public async Task<ResumenNominaResponse> CerrarMesAsync(int anio, int mes, CancellationToken ct)
    {
        Periodo.Validar(anio, mes);
        var (_, finMes) = Periodo.RangoMes(anio, mes);
        if (reloj.Hoy() <= finMes)
            throw new ConflictoException("El mes aún no ha terminado; solo se puede liquidar a partir del día siguiente a su cierre.");

        await CandadoCierre.WaitAsync(ct);
        try
        {
            if (await BuscarPeriodoAsync(anio, mes, ct) is not null)
                throw new ConflictoException($"El mes {mes:00}/{anio} ya fue liquidado.");

            var periodo = new PeriodoNomina { Anio = anio, Mes = mes, Estado = EstadoPeriodo.Cerrado, FechaCierre = DateTime.UtcNow };
            foreach (var liquidacion in await CalcularAsync(anio, mes, null, ct))
                periodo.Liquidaciones.Add(liquidacion);

            db.PeriodosNomina.Add(periodo);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
            {
                logger.LogWarning(ex, "Conflicto al cerrar {Mes}/{Anio}", mes, anio);
                throw new ConflictoException($"El mes {mes:00}/{anio} ya fue liquidado.");
            }

            logger.LogInformation("Mes {Mes}/{Anio} cerrado con {Cantidad} liquidaciones", mes, anio, periodo.Liquidaciones.Count);
        }
        finally
        {
            CandadoCierre.Release();
        }

        return await IntegrarAsync(anio, mes, ct);
    }

    public async Task<ResumenNominaResponse> IntegrarAsync(int anio, int mes, CancellationToken ct)
    {
        Periodo.Validar(anio, mes);
        var periodo = await db.PeriodosNomina.FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes, ct)
            ?? throw new ConflictoException("Primero se debe cerrar el mes.");

        var resumen = await ArmarResumenAsync(anio, mes, periodo, await LeerGuardadasAsync(periodo.Id, null, ct), ct);
        if (periodo.Estado == EstadoPeriodo.Integrado)
            return resumen;

        var referencia = await integracion.EnviarAsync(resumen, ct);

        periodo.Estado = EstadoPeriodo.Integrado;
        periodo.FechaIntegracion = DateTime.UtcNow;
        periodo.ReferenciaIntegracion = referencia;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Mes {Mes}/{Anio} integrado a nómina. Referencia: {Referencia}", mes, anio, referencia);
        return resumen with { Estado = Estado(periodo), FechaIntegracion = periodo.FechaIntegracion, ReferenciaIntegracion = referencia };
    }

    public async Task ProcesarCierresPendientesAsync(int diasGracia, CancellationToken ct)
    {
        var hoy = reloj.Hoy();
        var mesAnterior = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-1);

        // Días de gracia: permiten que los vendedores reporten las ventas del último día del mes
        if (hoy < new DateOnly(hoy.Year, hoy.Month, 1).AddDays(diasGracia))
            return;

        var periodo = await BuscarPeriodoAsync(mesAnterior.Year, mesAnterior.Month, ct);
        if (periodo is null)
            await CerrarMesAsync(mesAnterior.Year, mesAnterior.Month, ct);
        else if (periodo.Estado != EstadoPeriodo.Integrado)
            await IntegrarAsync(mesAnterior.Year, mesAnterior.Month, ct);   // reintento si la integración falló
    }

    // ----------------------------------------------------------------- privados

    /// <summary>Calcula en memoria (sin guardar) las liquidaciones de cada vendedor y quincena.</summary>
    private async Task<List<Liquidacion>> CalcularAsync(int anio, int mes, int? vendedorId, CancellationToken ct)
    {
        var rangos = await db.RangosComision.AsNoTracking().ToListAsync(ct);
        var (inicioMes, finMes) = Periodo.RangoMes(anio, mes);

        var ventas = db.Ventas.AsNoTracking().Where(v => v.Fecha >= inicioMes && v.Fecha <= finMes);
        if (vendedorId is not null)
            ventas = ventas.Where(v => v.VendedorId == vendedorId);

        // La suma se hace en la base de datos: viaja una fila por vendedor y quincena
        var totales = new Dictionary<(int VendedorId, int Quincena), decimal>();
        foreach (var q in new[] { Quincena.Primera, Quincena.Segunda })
        {
            var (desde, hasta) = Quincena.Rango(anio, mes, q);
            var sumas = await ventas
                .Where(v => v.Fecha >= desde && v.Fecha <= hasta)
                .GroupBy(v => v.VendedorId)
                .Select(g => new { VendedorId = g.Key, Total = g.Sum(v => v.Valor) })
                .ToListAsync(ct);

            foreach (var s in sumas)
                totales[(s.VendedorId, q)] = s.Total;
        }

        // Se liquida a los vendedores activos y a cualquiera que tenga ventas en el mes
        List<int> vendedores;
        if (vendedorId is not null)
        {
            vendedores = [vendedorId.Value];
        }
        else
        {
            var activos = await db.Vendedores.AsNoTracking().Where(v => v.Activo).Select(v => v.Id).ToListAsync(ct);
            vendedores = activos.Union(totales.Keys.Select(k => k.VendedorId)).Distinct().ToList();
        }

        var resultado = new List<Liquidacion>();
        foreach (var id in vendedores)
        {
            foreach (var q in new[] { Quincena.Primera, Quincena.Segunda })
            {
                var total = totales.GetValueOrDefault((id, q));
                var calculo = CalculadoraSalario.Calcular(total, rangos);
                resultado.Add(new Liquidacion
                {
                    VendedorId = id,
                    Quincena = q,
                    TotalVentas = calculo.TotalVentas,
                    Porcentaje = calculo.Porcentaje,
                    SalarioBasico = calculo.SalarioBasico,
                    AuxilioTransporte = calculo.AuxilioTransporte,
                    AuxilioAlimentacion = calculo.AuxilioAlimentacion,
                    TotalDevengado = calculo.TotalDevengado
                });
            }
        }

        return resultado;
    }

    private async Task<List<Liquidacion>> LeerGuardadasAsync(int periodoId, int? vendedorId, CancellationToken ct)
    {
        var query = db.Liquidaciones.AsNoTracking().Where(l => l.PeriodoId == periodoId);
        if (vendedorId is not null)
            query = query.Where(l => l.VendedorId == vendedorId);
        return await query.ToListAsync(ct);
    }

    private async Task<ResumenNominaResponse> ArmarResumenAsync(
        int anio, int mes, PeriodoNomina? periodo, List<Liquidacion> liquidaciones, CancellationToken ct)
    {
        var ids = liquidaciones.Select(l => l.VendedorId).Distinct().ToList();
        var datos = await db.Vendedores.AsNoTracking()
            .Where(v => ids.Contains(v.Id))
            .Select(v => new { v.Id, v.Documento, v.Nombre })
            .ToDictionaryAsync(v => v.Id, ct);

        var vendedores = liquidaciones
            .GroupBy(l => l.VendedorId)
            .Select(g => new ResumenVendedorDto(
                g.Key,
                datos[g.Key].Documento,
                datos[g.Key].Nombre,
                g.Sum(l => l.TotalVentas),
                g.Where(l => l.Quincena == Quincena.Primera).Sum(l => l.TotalDevengado),
                g.Where(l => l.Quincena == Quincena.Segunda).Sum(l => l.TotalDevengado),
                Sumar(g.Select(AConceptos))))
            .OrderBy(v => v.Nombre)
            .ToList();

        return new ResumenNominaResponse(
            anio, mes, Estado(periodo), periodo?.FechaCierre, periodo?.FechaIntegracion, periodo?.ReferenciaIntegracion,
            vendedores, vendedores.Sum(v => v.TotalVentas), Sumar(vendedores.Select(v => v.Pagar)));
    }

    private Task<PeriodoNomina?> BuscarPeriodoAsync(int anio, int mes, CancellationToken ct) =>
        db.PeriodosNomina.AsNoTracking().FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes, ct);

    private static string Estado(PeriodoNomina? periodo) =>
        periodo is null ? EstadosMes.Abierto : periodo.Estado.ToString().ToUpperInvariant();

    private static Liquidacion LiquidacionVacia(int vendedorId, int quincena) =>
        new() { VendedorId = vendedorId, Quincena = quincena };

    private static ConceptosDto AConceptos(Liquidacion l) =>
        new(l.SalarioBasico, l.AuxilioTransporte, l.AuxilioAlimentacion, l.TotalDevengado);

    private static ConceptosDto Sumar(IEnumerable<ConceptosDto> conceptos)
    {
        var lista = conceptos.ToList();
        return new ConceptosDto(
            lista.Sum(c => c.SalarioBasico),
            lista.Sum(c => c.AuxilioTransporte),
            lista.Sum(c => c.AuxilioAlimentacion),
            lista.Sum(c => c.Total));
    }
}
