namespace NominaVentas.Api.Domain.Entities;

public class Venta
{
    public int Id { get; set; }
    public int VendedorId { get; set; }
    public DateOnly Fecha { get; set; }
    public decimal Valor { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public Vendedor Vendedor { get; set; } = null!;
}
