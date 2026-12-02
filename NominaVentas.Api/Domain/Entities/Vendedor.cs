namespace NominaVentas.Api.Domain.Entities;

public class Vendedor
{
    public int Id { get; set; }
    public required string Documento { get; set; }
    public required string Nombre { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    public ICollection<Liquidacion> Liquidaciones { get; set; } = new List<Liquidacion>();
}
