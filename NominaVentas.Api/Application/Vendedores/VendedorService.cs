using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Api.Application.Vendedores;

public interface IVendedorService
{
    Task<IReadOnlyList<VendedorResponse>> ListarAsync(CancellationToken ct);
    Task<VendedorResponse> CrearAsync(CrearVendedorRequest request, CancellationToken ct);
    Task CambiarEstadoAsync(int id, bool activo, CancellationToken ct);
    Task CambiarClaveAsync(int id, string clave, CancellationToken ct);
}

public sealed class VendedorService(AppDbContext db, IPasswordHasher<Usuario> hasher) : IVendedorService
{
    public const int LongitudMinimaClave = 8;

    public async Task<IReadOnlyList<VendedorResponse>> ListarAsync(CancellationToken ct) =>
        await db.Vendedores.AsNoTracking()
            .OrderBy(v => v.Nombre)
            .Select(v => new VendedorResponse(v.Id, v.Documento, v.Nombre, v.Activo))
            .ToListAsync(ct);

    public async Task<VendedorResponse> CrearAsync(CrearVendedorRequest request, CancellationToken ct)
    {
        var documento = request.Documento?.Trim() ?? "";
        var nombre = request.Nombre?.Trim() ?? "";

        if (documento.Length is < 5 or > 20 || !documento.All(char.IsDigit))
            throw new ValidacionException("El documento debe tener entre 5 y 20 dígitos numéricos.");
        if (nombre.Length is < 3 or > 150)
            throw new ValidacionException("El nombre debe tener entre 3 y 150 caracteres.");
        ValidarClave(request.Clave);

        if (await db.Vendedores.AnyAsync(v => v.Documento == documento, ct) ||
            await db.Usuarios.AnyAsync(u => u.NombreUsuario == documento, ct))
            throw new ConflictoException("Ya existe un vendedor con ese documento.");

        // El usuario de ingreso del vendedor es su número de documento
        var vendedor = new Vendedor { Documento = documento, Nombre = nombre };
        var usuario = new Usuario { NombreUsuario = documento, ClaveHash = "", Rol = RolUsuario.Vendedor, Vendedor = vendedor };
        usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);

        return new VendedorResponse(vendedor.Id, vendedor.Documento, vendedor.Nombre, vendedor.Activo);
    }

    public async Task CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var vendedor = await db.Vendedores.FindAsync([id], ct)
            ?? throw new NoEncontradoException("El vendedor no existe.");

        vendedor.Activo = activo;
        await db.SaveChangesAsync(ct);
    }

    public async Task CambiarClaveAsync(int id, string clave, CancellationToken ct)
    {
        ValidarClave(clave);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.VendedorId == id, ct)
            ?? throw new NoEncontradoException("El vendedor no existe.");

        usuario.ClaveHash = hasher.HashPassword(usuario, clave);
        await db.SaveChangesAsync(ct);
    }

    private static void ValidarClave(string? clave)
    {
        if (string.IsNullOrWhiteSpace(clave) || clave.Length < LongitudMinimaClave)
            throw new ValidacionException($"La clave debe tener al menos {LongitudMinimaClave} caracteres.");
    }
}
