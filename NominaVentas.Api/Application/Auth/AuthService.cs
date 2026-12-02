using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Api.Application.Auth;

public interface IAuthService
{
    /// <returns>La identidad del usuario, o null si las credenciales no son válidas.</returns>
    Task<ClaimsPrincipal?> ValidarCredencialesAsync(LoginRequest request, CancellationToken ct);
}

public sealed class AuthService(AppDbContext db, IPasswordHasher<Usuario> hasher) : IAuthService
{
    public async Task<ClaimsPrincipal?> ValidarCredencialesAsync(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Usuario) || string.IsNullOrEmpty(request.Clave))
            return null;

        var usuario = await db.Usuarios
            .Include(u => u.Vendedor)
            .FirstOrDefaultAsync(u => u.NombreUsuario == request.Usuario.Trim(), ct);

        // Mismo resultado para "no existe" y "clave errada": no se revela qué usuarios existen
        if (usuario is null)
            return null;

        var verificacion = hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, request.Clave);
        if (verificacion == PasswordVerificationResult.Failed)
            return null;

        if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);
            await db.SaveChangesAsync(ct);
        }

        if (usuario.Rol == RolUsuario.Vendedor && usuario.Vendedor is not { Activo: true })
            return null;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.GivenName, usuario.Vendedor?.Nombre ?? "Administrador"),
            new(ClaimTypes.Role, usuario.Rol.ToString())
        };
        if (usuario.VendedorId is not null)
            claims.Add(new Claim(ClaimsPersonalizados.VendedorId, usuario.VendedorId.Value.ToString()));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
