namespace NominaVentas.Api.Domain.Entities;

public class Liquidacion
{
    public int Id { get; set; }
    public int PeriodoId { get; set; }
    public int VendedorId { get; set; }
    public int Quincena { get; set; }                // 1 = días 1-15, 2 = días 16-fin de mes
    public decimal TotalVentas { get; set; }
    public decimal Porcentaje { get; set; }
    public decimal SalarioBasico { get; set; }       // 65 %
    public decimal AuxilioTransporte { get; set; }   // 20 %
    public decimal AuxilioAlimentacion { get; set; } // 15 %
    public decimal TotalDevengado { get; set; }

    public PeriodoNomina Periodo { get; set; } = null!;
    public Vendedor Vendedor { get; set; } = null!;
}
