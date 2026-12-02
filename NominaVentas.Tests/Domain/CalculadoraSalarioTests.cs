using NominaVentas.Api.Domain.Calculos;
using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Tests.Domain;

public class CalculadoraSalarioTests
{
    private static readonly List<RangoComision> Rangos =
    [
        new() { MontoDesde = 0,       MontoHasta = 1_000_000,      Porcentaje = 20 },
        new() { MontoDesde = 1_000_001, MontoHasta = 2_000_000,    Porcentaje = 22 },
        new() { MontoDesde = 2_000_001, MontoHasta = 2_500_000,    Porcentaje = 24 },
        new() { MontoDesde = 2_500_001, MontoHasta = 3_500_000,    Porcentaje = 26 },
        new() { MontoDesde = 3_500_001, MontoHasta = 4_500_000,    Porcentaje = 27 },
        new() { MontoDesde = 4_500_001, MontoHasta = 99_999_999_999, Porcentaje = 29 },
    ];

    public static TheoryData<decimal, decimal> LimitesDeRangos => new()
    {
        { 0m, 20m },
        { 1_000_000m, 20m },
        { 1_000_000.50m, 22m },   // centavos: no debe quedar en el hueco entre rangos
        { 1_000_001m, 22m },
        { 2_000_000m, 22m },
        { 2_000_001m, 24m },
        { 2_500_000m, 24m },
        { 2_500_001m, 26m },
        { 3_500_001m, 27m },
        { 4_500_001m, 29m },
        { 150_000_000_000m, 29m }, // por encima del tope máximo
    };

    [Theory]
    [MemberData(nameof(LimitesDeRangos))]
    public void ObtenerPorcentaje_RespetaLosLimitesDeCadaRango(decimal ventas, decimal esperado)
    {
        Assert.Equal(esperado, CalculadoraSalario.ObtenerPorcentaje(ventas, Rangos));
    }

    [Fact]
    public void Calcular_EjemploDelEnunciado_GabrielVargas()
    {
        var r = CalculadoraSalario.Calcular(2_500_000m, Rangos);

        Assert.Equal(24m, r.Porcentaje);
        Assert.Equal(600_000m, r.TotalDevengado);
        Assert.Equal(390_000m, r.SalarioBasico);
        Assert.Equal(120_000m, r.AuxilioTransporte);
        Assert.Equal(90_000m, r.AuxilioAlimentacion);
    }

    [Theory]
    [InlineData(1_234_567.89)]
    [InlineData(333_333.33)]
    [InlineData(4_500_001)]
    public void Calcular_LaSumaDeConceptosEsIgualAlTotal(double ventas)
    {
        var r = CalculadoraSalario.Calcular((decimal)ventas, Rangos);

        Assert.Equal(r.TotalDevengado, r.SalarioBasico + r.AuxilioTransporte + r.AuxilioAlimentacion);
    }

    [Fact]
    public void Calcular_VentasNegativas_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CalculadoraSalario.Calcular(-1m, Rangos));
    }

    [Fact]
    public void Calcular_SinRangos_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => CalculadoraSalario.Calcular(100m, []));
    }

    [Theory]
    [InlineData(2026, 2, 15, 1)]
    [InlineData(2026, 2, 16, 2)]
    [InlineData(2026, 2, 28, 2)]
    public void Quincena_DeFecha(int anio, int mes, int dia, int esperada)
    {
        Assert.Equal(esperada, Quincena.DeFecha(new DateOnly(anio, mes, dia)));
    }

    [Fact]
    public void Quincena_RangoSegunda_TerminaElUltimoDiaDelMes()
    {
        var (inicio, fin) = Quincena.Rango(2028, 2, Quincena.Segunda);   // año bisiesto

        Assert.Equal(new DateOnly(2028, 2, 16), inicio);
        Assert.Equal(new DateOnly(2028, 2, 29), fin);
    }

    [Theory]
    [InlineData(800_000, 22, 200_001)]
    [InlineData(2_500_000, 26, 1)]
    public void SiguienteRango_IndicaPorcentajeYFaltante(double ventas, double porcentaje, double faltante)
    {
        var s = CalculadoraSalario.ObtenerSiguienteRango((decimal)ventas, Rangos);

        Assert.NotNull(s);
        Assert.Equal((decimal)porcentaje, s.Porcentaje);
        Assert.Equal((decimal)faltante, s.Faltante);
    }

    [Fact]
    public void SiguienteRango_EnElMaximo_EsNull()
    {
        Assert.Null(CalculadoraSalario.ObtenerSiguienteRango(5_000_000m, Rangos));
    }
}
