using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Infrastructure.Data.Configurations;

public class PeriodoNominaConfiguration : IEntityTypeConfiguration<PeriodoNomina>
{
    public void Configure(EntityTypeBuilder<PeriodoNomina> builder)
    {
        builder.ToTable("periodos_nomina", t => t.HasCheckConstraint("ck_periodos_nomina_mes", "mes BETWEEN 1 AND 12"));
        builder.HasIndex(p => new { p.Anio, p.Mes }).IsUnique();   // un cierre por mes
        builder.Property(p => p.ReferenciaIntegracion).HasMaxLength(200);

        builder.Property(p => p.Estado)
            .HasMaxLength(20)
            .HasConversion(
                estado => estado.ToString().ToUpperInvariant(),
                texto => Enum.Parse<EstadoPeriodo>(texto, ignoreCase: true));
    }
}
