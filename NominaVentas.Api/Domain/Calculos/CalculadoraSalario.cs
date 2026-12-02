using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Api.Domain.Calculos;

/// <summary>
/// Reglas de negocio del sueldo. Es una clase pura: no usa base de datos ni fechas del sistema,
/// por eso se puede probar con pruebas unitarias simples.
/// </summary>
public static class CalculadoraSalario
{
    public static decimal ObtenerPorcentaje(decimal totalVentas, IReadOnlyCollection<RangoComision> rangos)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalVentas);
        var ordenados = Ordenar(rangos);

        // Se compara contra el tope del rango para que valores con centavos
        // (ej. 1.000.000,50) caigan en el rango siguiente y no queden en un hueco.
        var rango = ordenados.FirstOrDefault(r => totalVentas <= r.MontoHasta) ?? ordenados[^1];
        return rango.Porcentaje;
    }

    public static ResultadoSalario Calcular(decimal totalVentas, IReadOnlyCollection<RangoComision> rangos)
    {
        var porcentaje = ObtenerPorcentaje(totalVentas, rangos);
        var total = Redondear(totalVentas * porcentaje / 100m);

        var basico = Redondear(total * DistribucionSalario.SalarioBasico);
        var transporte = Redondear(total * DistribucionSalario.AuxilioTransporte);
        var alimentacion = total - basico - transporte;   // el resto: garantiza que la suma sea exacta

        return new ResultadoSalario(totalVentas, porcentaje, basico, transporte, alimentacion, total);
    }

    /// <summary>Devuelve el rango siguiente al actual, o null si ya está en el porcentaje máximo.</summary>
    public static SiguienteRango? ObtenerSiguienteRango(decimal totalVentas, IReadOnlyCollection<RangoComision> rangos)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalVentas);
        var siguiente = Ordenar(rangos).FirstOrDefault(r => r.MontoDesde > totalVentas);

        return siguiente is null
            ? null
            : new SiguienteRango(siguiente.Porcentaje, siguiente.MontoDesde, siguiente.MontoDesde - totalVentas);
    }

    private static List<RangoComision> Ordenar(IReadOnlyCollection<RangoComision> rangos)
    {
        if (rangos.Count == 0)
            throw new InvalidOperationException("No hay rangos de comisión configurados.");

        return rangos.OrderBy(r => r.MontoHasta).ToList();
    }

    private static decimal Redondear(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
