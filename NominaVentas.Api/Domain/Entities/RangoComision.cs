namespace NominaVentas.Api.Domain.Entities;

public class RangoComision
{
    public int Id { get; set; }
    public decimal MontoDesde { get; set; }
    public decimal MontoHasta { get; set; }
    public decimal Porcentaje { get; set; }
}
