using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.Property(u => u.NombreUsuario).HasMaxLength(50);
        builder.Property(u => u.ClaveHash).HasMaxLength(200);
        builder.HasIndex(u => u.NombreUsuario).IsUnique();

        // En la base se guarda 'ADMIN' / 'VENDEDOR'
        builder.Property(u => u.Rol)
            .HasMaxLength(20)
            .HasConversion(
                rol => rol.ToString().ToUpperInvariant(),
                texto => Enum.Parse<RolUsuario>(texto, ignoreCase: true));

        builder.HasOne(u => u.Vendedor)
            .WithMany()
            .HasForeignKey(u => u.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
