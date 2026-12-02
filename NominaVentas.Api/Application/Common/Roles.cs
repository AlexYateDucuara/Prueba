using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Application.Common;

/// <summary>Nombres de rol usados en [Authorize(Roles = ...)].</summary>
public static class Roles
{
    public const string Admin = nameof(RolUsuario.Admin);
    public const string Vendedor = nameof(RolUsuario.Vendedor);
}

public static class ClaimsPersonalizados
{
    public const string VendedorId = "vendedor_id";
}
