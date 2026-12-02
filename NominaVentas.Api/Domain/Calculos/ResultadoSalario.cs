namespace NominaVentas.Api.Domain.Calculos;

public sealed record ResultadoSalario(
    decimal TotalVentas,
    decimal Porcentaje,
    decimal SalarioBasico,
    decimal AuxilioTransporte,
    decimal AuxilioAlimentacion,
    decimal TotalDevengado);
