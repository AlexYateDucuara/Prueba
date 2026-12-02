using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class RangoComisionConfiguration : IEntityTypeConfiguration<RangoComision>
{
    public void Configure(EntityTypeBuilder<RangoComision> builder)
    {
        builder.ToTable("rangos_comision");
        builder.Property(r => r.MontoDesde).HasPrecision(15, 2);
        builder.Property(r => r.MontoHasta).HasPrecision(15, 2);
        builder.Property(r => r.Porcentaje).HasPrecision(5, 2);

        // Tabla de porcentajes del enunciado (se crea con la migración inicial)
        builder.HasData(
            new RangoComision { Id = 1, MontoDesde = 0,         MontoHasta = 1_000_000,      Porcentaje = 20 },
            new RangoComision { Id = 2, MontoDesde = 1_000_001, MontoHasta = 2_000_000,      Porcentaje = 22 },
            new RangoComision { Id = 3, MontoDesde = 2_000_001, MontoHasta = 2_500_000,      Porcentaje = 24 },
            new RangoComision { Id = 4, MontoDesde = 2_500_001, MontoHasta = 3_500_000,      Porcentaje = 26 },
            new RangoComision { Id = 5, MontoDesde = 3_500_001, MontoHasta = 4_500_000,      Porcentaje = 27 },
            new RangoComision { Id = 6, MontoDesde = 4_500_001, MontoHasta = 99_999_999_999, Porcentaje = 29 });
    }
}
