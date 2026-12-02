using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("ventas", t => t.HasCheckConstraint("ck_ventas_valor", "valor > 0"));
        builder.Property(v => v.Valor).HasPrecision(15, 2);
        builder.HasIndex(v => new { v.VendedorId, v.Fecha });

        builder.HasOne(v => v.Vendedor)
            .WithMany(x => x.Ventas)
            .HasForeignKey(v => v.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
