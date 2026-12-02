using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NominaVentas.Api.Application.Common;

namespace NominaVentas.Api.Api.Errores;

/// <summary>
/// Convierte las excepciones en respuestas ProblemDetails (RFC 7807).
/// Los errores de negocio muestran su mensaje; los inesperados se registran
/// en el log y al cliente solo le llega un mensaje genérico.
/// </summary>
public sealed class ManejadorGlobalExcepciones(
    IProblemDetailsService problemDetails,
    ILogger<ManejadorGlobalExcepciones> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        ProblemDetails problema;
        if (exception is ExcepcionNegocio negocio)
        {
            problema = new ProblemDetails { Status = negocio.CodigoHttp, Title = negocio.Message };
        }
        else
        {
            logger.LogError(exception, "Error no controlado en {Ruta}", context.Request.Path);
            problema = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado. Intente de nuevo más tarde."
            };
        }

        context.Response.StatusCode = problema.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problema,
            Exception = exception
        });
    }
}
