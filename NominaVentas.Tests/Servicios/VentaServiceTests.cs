using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Ventas;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Infrastructure.Data;
using NominaVentas.Tests.Infraestructura;

namespace NominaVentas.Tests.Servicios;

public class VentaServiceTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 2);

    private static (VentaService Servicio, AppDbContext Db, Vendedor Vendedor) Crear()
    {
        var db = BaseDatosPrueba.Crear();
        var vendedor = db.AgregarVendedor("1010101010", "Gabriel Vargas");
        return (new VentaService(db, new RelojFijo(Hoy)), db, vendedor);
    }

    [Fact]
    public async Task Registrar_VentaValida_QuedaGuardada()
    {
        var (servicio, db, vendedor) = Crear();

        var venta = await servicio.RegistrarAsync(vendedor.Id, new RegistrarVentaRequest(Hoy, 350_000m), default);

        Assert.True(venta.Id > 0);
        Assert.Single(db.Ventas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(100_000_000_000)]
    [InlineData(10.555)]
    public async Task Registrar_ValorInvalido_LanzaValidacion(double valor)
    {
        var (servicio, _, vendedor) = Crear();

        await Assert.ThrowsAsync<ValidacionException>(() =>
            servicio.RegistrarAsync(vendedor.Id, new RegistrarVentaRequest(Hoy, (decimal)valor), default));
    }

    [Fact]
    public async Task Registrar_FechaFutura_LanzaValidacion()
    {
        var (servicio, _, vendedor) = Crear();

        await Assert.ThrowsAsync<ValidacionException>(() =>
            servicio.RegistrarAsync(vendedor.Id, new RegistrarVentaRequest(Hoy.AddDays(1), 1000m), default));
    }

    [Fact]
    public async Task Registrar_EnMesCerrado_LanzaConflicto()
    {
        var (servicio, db, vendedor) = Crear();
        db.PeriodosNomina.Add(new PeriodoNomina { Anio = 2026, Mes = 11 });
        db.SaveChanges();

        await Assert.ThrowsAsync<ConflictoException>(() =>
            servicio.RegistrarAsync(vendedor.Id, new RegistrarVentaRequest(new DateOnly(2026, 11, 30), 1000m), default));
    }

    [Fact]
    public async Task Eliminar_VentaDeOtroVendedor_NoSePermite()
    {
        var (servicio, db, vendedor) = Crear();
        var otro = db.AgregarVendedor("2020202020", "Otro Vendedor");
        db.AgregarVenta(otro, Hoy, 1000m);
        var idVentaAjena = db.Ventas.Single().Id;

        await Assert.ThrowsAsync<NoEncontradoException>(() => servicio.EliminarAsync(vendedor.Id, idVentaAjena, default));
        Assert.Single(db.Ventas);
    }

    [Fact]
    public async Task Listar_SoloDevuelveVentasPropiasDelMes()
    {
        var (servicio, db, vendedor) = Crear();
        var otro = db.AgregarVendedor("2020202020", "Otro Vendedor");
        db.AgregarVenta(vendedor, new DateOnly(2026, 12, 1), 100m);
        db.AgregarVenta(vendedor, new DateOnly(2026, 11, 30), 200m);   // otro mes
        db.AgregarVenta(otro, new DateOnly(2026, 12, 1), 300m);        // otro vendedor

        var ventas = await servicio.ListarAsync(vendedor.Id, 2026, 12, default);

        Assert.Equal(100m, Assert.Single(ventas).Valor);
    }
}
