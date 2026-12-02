using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Domain.Entities;

/// <summary>
/// Mes liquidado. Solo existe un registro por mes cuando ya fue cerrado;
/// si no existe, el mes está abierto y se pueden seguir registrando ventas.
/// </summary>
public class PeriodoNomina
{
    public int Id { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public EstadoPeriodo Estado { get; set; } = EstadoPeriodo.Cerrado;
    public DateTime FechaCierre { get; set; } = DateTime.UtcNow;
    public DateTime? FechaIntegracion { get; set; }
    public string? ReferenciaIntegracion { get; set; }   // ej. nombre del archivo enviado a nómina

    public ICollection<Liquidacion> Liquidaciones { get; set; } = new List<Liquidacion>();
}
