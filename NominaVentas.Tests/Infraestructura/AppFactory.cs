using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Nomina;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Tests.Infraestructura;

/// <summary>
/// Levanta la API completa en memoria (sin PostgreSQL ni archivos) para pruebas de integración.
/// </summary>
public sealed class AppFactory : WebApplicationFactory<Program>
{
    public const string ClaveAdmin = "AdminPruebas1*";
    private readonly string _nombreBase = Guid.NewGuid().ToString();

    public RelojFijo Reloj { get; } = new(new DateOnly(2026, 12, 2));
    public NominaIntegracionFalsa Integracion { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Seguridad:ClaveAdminInicial", ClaveAdmin);
        builder.UseSetting("Seguridad:CargarDatosDemo", "false");
        builder.UseSetting("Nomina:CierreAutomatico", "false");

        builder.ConfigureServices(services =>
        {
            // Reemplaza PostgreSQL por una base en memoria
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_nombreBase));

            services.RemoveAll<IReloj>();
            services.AddSingleton<IReloj>(Reloj);
            services.RemoveAll<INominaIntegracion>();
            services.AddSingleton<INominaIntegracion>(Integracion);
        });
    }
}
