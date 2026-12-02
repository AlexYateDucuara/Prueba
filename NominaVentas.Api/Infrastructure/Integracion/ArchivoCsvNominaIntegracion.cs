using Microsoft.Extensions.Options;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Application.Nomina;

namespace NominaVentas.Api.Infrastructure.Integracion;

/// <summary>
/// Integración por archivo plano: deja el CSV del mes en la carpeta que lee el sistema de nómina.
/// </summary>
public sealed class ArchivoCsvNominaIntegracion(
    IOptions<NominaOptions> opciones,
    IHostEnvironment entorno,
    ILogger<ArchivoCsvNominaIntegracion> logger) : INominaIntegracion
{
    public async Task<string> EnviarAsync(ResumenNominaResponse resumen, CancellationToken ct)
    {
        var carpeta = Path.Combine(entorno.ContentRootPath, opciones.Value.CarpetaIntegracion);
        Directory.CreateDirectory(carpeta);

        var nombre = NominaCsv.NombreArchivo(resumen.Anio, resumen.Mes);
        var ruta = Path.Combine(carpeta, nombre);

        // Se escribe en un temporal y luego se renombra: nómina nunca lee un archivo a medias
        var temporal = ruta + ".tmp";
        await File.WriteAllBytesAsync(temporal, NominaCsv.Generar(resumen), ct);
        File.Move(temporal, ruta, overwrite: true);

        logger.LogInformation("Archivo de nómina generado en {Ruta}", ruta);
        return nombre;
    }
}
