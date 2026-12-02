namespace NominaVentas.Api.Domain.Calculos;

/// <summary>Cuánto le falta vender a un vendedor para subir al siguiente porcentaje.</summary>
public sealed record SiguienteRango(decimal Porcentaje, decimal MontoDesde, decimal Faltante);
