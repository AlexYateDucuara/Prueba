using Microsoft.Extensions.Logging.Abstractions;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Infrastructure.Data;
using NominaVentas.Tests.Infraestructura;

namespace NominaVentas.Tests.Servicios;

public class LiquidacionServiceTests
{
    private readonly AppDbContext _db = BaseDatosPrueba.Crear();
    private readonly RelojFijo _reloj = new(new DateOnly(2026, 12, 2));
    private readonly NominaIntegracionFalsa _integracion = new();

    private LiquidacionService Servicio() =>
        new(_db, _reloj, _integracion, NullLogger<LiquidacionService>.Instance);

    [Fact]
    public async Task Devengado_SeCalculaPorQuincena_EjemploDelEnunciado()
    {
        var gabriel = _db.AgregarVendedor("1010101010", "Gabriel Vargas");
        _db.AgregarVenta(gabriel, new DateOnly(2026, 11, 3), 1_200_000m);
        _db.AgregarVenta(gabriel, new DateOnly(2026, 11, 15), 1_300_000m);   // último día de la 1ª quincena
        _db.AgregarVenta(gabriel, new DateOnly(2026, 11, 16), 900_000m);     // primer día de la 2ª quincena

        var d = await Servicio().ObtenerDevengadoAsync(gabriel.Id, 2026, 11, default);

        Assert.Equal(EstadosMes.Abierto, d.Estado);
        Assert.Equal(2_500_000m, d.Quincenas[0].TotalVentas);
        Assert.Equal(24m, d.Quincenas[0].Porcentaje);
        Assert.Equal(new ConceptosDto(390_000m, 120_000m, 90_000m, 600_000m), d.Quincenas[0].Devengado);
        Assert.Equal(900_000m, d.Quincenas[1].TotalVentas);
        Assert.Equal(180_000m, d.Quincenas[1].Devengado.Total);            // 20 %
        Assert.Equal(780_000m, d.TotalMes.Total);
    }

    [Fact]
    public async Task Devengado_MesActual_IndicaCuantoFaltaParaElSiguienteRango()
    {
        var v = _db.AgregarVendedor("1010101010", "Gabriel Vargas");
        _db.AgregarVenta(v, new DateOnly(2026, 12, 1), 800_000m);

        var d = await Servicio().ObtenerDevengadoAsync(v.Id, 2026, 12, default);

        Assert.Equal(1, d.QuincenaActual);
        Assert.Equal(new SiguienteRangoDto(22m, 200_001m), d.SiguienteRango);
    }

    [Fact]
    public async Task CerrarMes_SinTerminar_LanzaConflicto()
    {
        await Assert.ThrowsAsync<ConflictoException>(() => Servicio().CerrarMesAsync(2026, 12, default));
    }

    [Fact]
    public async Task CerrarMes_GuardaLiquidacionesYEnviaANomina()
    {
        var a = _db.AgregarVendedor("1", "Ana Activa");
        var b = _db.AgregarVendedor("2", "Beto Sin Ventas");
        _db.AgregarVendedor("3", "Inactivo Sin Ventas", activo: false);
        _db.AgregarVenta(a, new DateOnly(2026, 11, 10), 3_000_000m);   // 26 % = 780.000

        var resumen = await Servicio().CerrarMesAsync(2026, 11, default);

        Assert.Equal("INTEGRADO", resumen.Estado);
        Assert.Equal(4, _db.Liquidaciones.Count());                       // 2 vendedores activos x 2 quincenas
        Assert.DoesNotContain(resumen.Vendedores, v => v.Nombre == "Inactivo Sin Ventas");
        Assert.Equal(780_000m, resumen.Vendedores.Single(v => v.VendedorId == a.Id).Pagar.Total);
        Assert.Equal(0m, resumen.Vendedores.Single(v => v.VendedorId == b.Id).Pagar.Total);
        Assert.Single(_integracion.Enviados);
    }

    [Fact]
    public async Task CerrarMes_DosVeces_LanzaConflicto()
    {
        await Servicio().CerrarMesAsync(2026, 11, default);

        await Assert.ThrowsAsync<ConflictoException>(() => Servicio().CerrarMesAsync(2026, 11, default));
    }

    [Fact]
    public async Task CerrarMes_IncluyeVendedorInactivoSiTuvoVentas()
    {
        var v = _db.AgregarVendedor("1", "Retirado", activo: false);
        _db.AgregarVenta(v, new DateOnly(2026, 11, 20), 1_000_000m);

        var resumen = await Servicio().CerrarMesAsync(2026, 11, default);

        Assert.Equal(200_000m, Assert.Single(resumen.Vendedores).Pagar.Total);
    }

    [Fact]
    public async Task CerrarMes_SiFallaNomina_QuedaCerradoYSePuedeReintentar()
    {
        _db.AgregarVendedor("1", "Ana");
        _integracion.Fallar = true;

        await Assert.ThrowsAsync<IOException>(() => Servicio().CerrarMesAsync(2026, 11, default));
        Assert.Equal("CERRADO", (await Servicio().ListarPeriodosAsync(default)).Single().Estado);

        _integracion.Fallar = false;
        var resumen = await Servicio().IntegrarAsync(2026, 11, default);

        Assert.Equal("INTEGRADO", resumen.Estado);
    }

    [Fact]
    public async Task Resumen_DeMesCerrado_UsaValoresGuardados()
    {
        var v = _db.AgregarVendedor("1", "Ana");
        _db.AgregarVenta(v, new DateOnly(2026, 11, 5), 1_000_000m);
        await Servicio().CerrarMesAsync(2026, 11, default);

        // Aunque cambie la tabla de porcentajes, lo liquidado no se recalcula
        foreach (var r in _db.RangosComision) r.Porcentaje = 50m;
        _db.SaveChanges();

        var resumen = await Servicio().ObtenerResumenAsync(2026, 11, default);
        Assert.Equal(200_000m, resumen.Totales.Total);
    }

    [Fact]
    public async Task ProcesarPendientes_RespetaDiasDeGracia()
    {
        _db.AgregarVendedor("1", "Ana");
        _reloj.Fecha = new DateOnly(2026, 12, 1);

        await Servicio().ProcesarCierresPendientesAsync(diasGracia: 1, default);
        Assert.Empty(_db.PeriodosNomina);

        _reloj.Fecha = new DateOnly(2026, 12, 2);
        await Servicio().ProcesarCierresPendientesAsync(diasGracia: 1, default);
        Assert.Single(_db.PeriodosNomina);
    }
}
