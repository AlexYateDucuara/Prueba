using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Domain.Entities;

public class Usuario
{
    public int Id { get; set; }
    public required string NombreUsuario { get; set; }
    public required string ClaveHash { get; set; }
    public RolUsuario Rol { get; set; }

    public int? VendedorId { get; set; }   // null para el administrador
    public Vendedor? Vendedor { get; set; }
}
