namespace NominaVentas.Api.Application.Common;

public static class Periodo
{
    public static void Validar(int anio, int mes)
    {
        if (anio is < 2000 or > 2100) throw new ValidacionException("El año no es válido.");
        if (mes is < 1 or > 12) throw new ValidacionException("El mes debe estar entre 1 y 12.");
    }

    public static (DateOnly Inicio, DateOnly Fin) RangoMes(int anio, int mes)
    {
        var inicio = new DateOnly(anio, mes, 1);
        return (inicio, inicio.AddMonths(1).AddDays(-1));
    }
}
