namespace NominaVentas.Api.Application.Ventas;

public sealed record RegistrarVentaRequest(DateOnly Fecha, decimal Valor);

public sealed record VentaResponse(int Id, DateOnly Fecha, decimal Valor, DateTime FechaRegistro);
