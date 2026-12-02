namespace NominaVentas.Api.Application.Common;

/// <summary>
/// Error esperado del negocio. El manejador global lo convierte en una respuesta HTTP
/// con el código indicado y un mensaje claro para el usuario.
/// </summary>
public abstract class ExcepcionNegocio(string mensaje, int codigoHttp) : Exception(mensaje)
{
    public int CodigoHttp { get; } = codigoHttp;
}

/// <summary>Datos de entrada inválidos (400).</summary>
public sealed class ValidacionException(string mensaje) : ExcepcionNegocio(mensaje, StatusCodes.Status400BadRequest);

/// <summary>El recurso no existe o no pertenece al usuario (404).</summary>
public sealed class NoEncontradoException(string mensaje) : ExcepcionNegocio(mensaje, StatusCodes.Status404NotFound);

/// <summary>La operación choca con el estado actual, ej. mes ya cerrado (409).</summary>
public sealed class ConflictoException(string mensaje) : ExcepcionNegocio(mensaje, StatusCodes.Status409Conflict);
