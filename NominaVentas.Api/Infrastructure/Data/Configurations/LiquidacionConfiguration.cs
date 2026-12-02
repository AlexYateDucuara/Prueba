using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class LiquidacionConfiguration : IEntityTypeConfiguration<Liquidacion>
{
    public void Configure(EntityTypeBuilder<Liquidacion> builder)
    {
        builder.ToTable("liquidaciones", t => t.HasCheckConstraint("ck_liquidaciones_quincena", "quincena IN (1, 2)"));

        builder.Property(l => l.TotalVentas).HasPrecision(15, 2);
        builder.Property(l => l.Porcentaje).HasPrecision(5, 2);
        builder.Property(l => l.SalarioBasico).HasPrecision(15, 2);
        builder.Property(l => l.AuxilioTransporte).HasPrecision(15, 2);
        builder.Property(l => l.AuxilioAlimentacion).HasPrecision(15, 2);
        builder.Property(l => l.TotalDevengado).HasPrecision(15, 2);

        // Un vendedor solo tiene una liquidación por quincena en cada periodo
        builder.HasIndex(l => new { l.PeriodoId, l.VendedorId, l.Quincena }).IsUnique();

        builder.HasOne(l => l.Periodo)
            .WithMany(p => p.Liquidaciones)
            .HasForeignKey(l => l.PeriodoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.Vendedor)
            .WithMany(v => v.Liquidaciones)
            .HasForeignKey(l => l.VendedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
