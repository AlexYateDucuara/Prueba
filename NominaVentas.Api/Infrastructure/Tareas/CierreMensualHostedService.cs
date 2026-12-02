using Microsoft.Extensions.Options;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;

namespace NominaVentas.Api.Infrastructure.Tareas;

/// <summary>
/// Tarea en segundo plano: cuando termina el mes, liquida a todos los vendedores
/// y envía los valores al sistema de nómina sin intervención manual.
/// </summary>
public sealed class CierreMensualHostedService(
    IServiceScopeFactory scopes,
    IOptions<NominaOptions> opciones,
    ILogger<CierreMensualHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = opciones.Value;
        if (!config.CierreAutomatico)
        {
            logger.LogInformation("Cierre mensual automático deshabilitado");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, config.IntervaloRevisionMinutos)));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<ILiquidacionService>();
                await servicio.ProcesarCierresPendientesAsync(config.DiasGraciaCierre, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // No se detiene el servicio: se reintenta en la siguiente revisión
                logger.LogError(ex, "Error en el cierre mensual automático");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
