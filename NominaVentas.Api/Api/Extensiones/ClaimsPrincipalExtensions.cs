using System.Security.Claims;
using NominaVentas.Api.Application.Common;

namespace NominaVentas.Api.Api.Extensiones;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id del vendedor autenticado. Siempre sale de la cookie, nunca del body de la petición.</summary>
    public static int ObtenerVendedorId(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(ClaimsPersonalizados.VendedorId), out var id)
            ? id
            : throw new UnauthorizedAccessException("El usuario no es un vendedor.");
}
