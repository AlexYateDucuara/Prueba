namespace NominaVentas.Api.Application.Liquidaciones;

public sealed record ConceptosDto(
    decimal SalarioBasico,
    decimal AuxilioTransporte,
    decimal AuxilioAlimentacion,
    decimal Total);

public sealed record QuincenaDevengadoDto(
    int Quincena,
    DateOnly Desde,
    DateOnly Hasta,
    decimal TotalVentas,
    decimal Porcentaje,
    ConceptosDto Devengado);

public sealed record SiguienteRangoDto(decimal Porcentaje, decimal Faltante);

/// <summary>Lo que ve el vendedor: cuánto lleva devengado en el mes.</summary>
public sealed record DevengadoResponse(
    int Anio,
    int Mes,
    string Estado,
    IReadOnlyList<QuincenaDevengadoDto> Quincenas,
    decimal TotalVentasMes,
    ConceptosDto TotalMes,
    int? QuincenaActual,
    SiguienteRangoDto? SiguienteRango);

public sealed record ResumenVendedorDto(
    int VendedorId,
    string Documento,
    string Nombre,
    decimal TotalVentas,
    decimal DevengadoQuincena1,
    decimal DevengadoQuincena2,
    ConceptosDto Pagar);

/// <summary>Lo que ve el administrador: valores a pagar por vendedor en el mes.</summary>
public sealed record ResumenNominaResponse(
    int Anio,
    int Mes,
    string Estado,
    DateTime? FechaCierre,
    DateTime? FechaIntegracion,
    string? ReferenciaIntegracion,
    IReadOnlyList<ResumenVendedorDto> Vendedores,
    decimal TotalVentas,
    ConceptosDto Totales);

public sealed record PeriodoResponse(
    int Anio,
    int Mes,
    string Estado,
    DateTime FechaCierre,
    DateTime? FechaIntegracion,
    string? ReferenciaIntegracion);

public static class EstadosMes
{
    public const string Abierto = "ABIERTO";
}
