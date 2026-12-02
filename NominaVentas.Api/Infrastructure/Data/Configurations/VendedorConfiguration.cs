using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class VendedorConfiguration : IEntityTypeConfiguration<Vendedor>
{
    public void Configure(EntityTypeBuilder<Vendedor> builder)
    {
        builder.ToTable("vendedores");
        builder.Property(v => v.Documento).HasMaxLength(20);
        builder.Property(v => v.Nombre).HasMaxLength(150);
        builder.HasIndex(v => v.Documento).IsUnique();
    }
}
