using Microsoft.Extensions.Options;

namespace NominaVentas.Api.Application.Common;

/// <summary>
/// Fecha actual del negocio (hora de Colombia). Se abstrae para poder probar
/// reglas como "no se permiten ventas futuras" o "el mes ya terminó".
/// </summary>
public interface IReloj
{
    DateOnly Hoy();
}

public sealed class Reloj(TimeProvider timeProvider, IOptions<NominaOptions> opciones) : IReloj
{
    private readonly TimeZoneInfo _zona = ObtenerZona(opciones.Value.ZonaHoraria);

    public DateOnly Hoy() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zona).DateTime);

    private static TimeZoneInfo ObtenerZona(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Local; }
    }
}
