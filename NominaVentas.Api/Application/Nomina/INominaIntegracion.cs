using NominaVentas.Api.Application.Liquidaciones;

namespace NominaVentas.Api.Application.Nomina;

/// <summary>
/// Envía al sistema de nómina de la organización los valores a pagar de un mes.
/// La implementación actual deja un archivo CSV en una carpeta compartida; para conectarse
/// por API o base de datos basta con crear otra implementación y registrarla en Program.cs.
/// </summary>
public interface INominaIntegracion
{
    /// <returns>Referencia del envío (ej. nombre del archivo o id de la transacción).</returns>
    Task<string> EnviarAsync(ResumenNominaResponse resumen, CancellationToken ct);
}
