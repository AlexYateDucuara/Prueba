namespace NominaVentas.Api.Domain.Calculos;

public static class Quincena
{
    public const int Primera = 1;   // días 1 al 15
    public const int Segunda = 2;   // día 16 al fin de mes

    public static int DeFecha(DateOnly fecha) => fecha.Day <= 15 ? Primera : Segunda;

    public static (DateOnly Inicio, DateOnly Fin) Rango(int anio, int mes, int quincena)
    {
        var inicioMes = new DateOnly(anio, mes, 1);
        var finMes = inicioMes.AddMonths(1).AddDays(-1);

        return quincena switch
        {
            Primera => (inicioMes, new DateOnly(anio, mes, 15)),
            Segunda => (new DateOnly(anio, mes, 16), finMes),
            _ => throw new ArgumentOutOfRangeException(nameof(quincena), "La quincena debe ser 1 o 2.")
        };
    }
}
