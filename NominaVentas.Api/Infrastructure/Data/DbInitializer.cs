using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Domain.Enums;

namespace NominaVentas.Api.Infrastructure.Data;

/// <summary>Crea/actualiza la base de datos y los datos iniciales al arrancar la aplicación.</summary>
public static class DbInitializer
{
    public const string ClaveDemoVendedores = "Vendedor123*";

    public static async Task InicializarAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var hasher = sp.GetRequiredService<IPasswordHasher<Usuario>>();
        var seguridad = sp.GetRequiredService<IOptions<SeguridadOptions>>().Value;
        var reloj = sp.GetRequiredService<IReloj>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbInitializer));

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync(ct);    // crea la base y las tablas si no existen
        else
            await db.Database.EnsureCreatedAsync(ct);

        await CrearAdministradorAsync(db, hasher, seguridad, logger, ct);

        if (seguridad.CargarDatosDemo && !await db.Vendedores.AnyAsync(ct))
            await CargarDatosDemoAsync(db, hasher, reloj, logger, ct);
    }

    private static async Task CrearAdministradorAsync(
        AppDbContext db, IPasswordHasher<Usuario> hasher, SeguridadOptions seguridad, ILogger logger, CancellationToken ct)
    {
        if (await db.Usuarios.AnyAsync(u => u.Rol == RolUsuario.Admin, ct))
            return;

        if (string.IsNullOrWhiteSpace(seguridad.ClaveAdminInicial))
        {
            logger.LogWarning("No existe administrador y no se configuró Seguridad:ClaveAdminInicial");
            return;
        }

        var admin = new Usuario { NombreUsuario = seguridad.UsuarioAdmin, ClaveHash = "", Rol = RolUsuario.Admin };
        admin.ClaveHash = hasher.HashPassword(admin, seguridad.ClaveAdminInicial);
        db.Usuarios.Add(admin);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Usuario administrador '{Usuario}' creado", admin.NombreUsuario);
    }

    /// <summary>Vendedores y ventas de ejemplo (mes anterior y mes actual) para demostrar la aplicación.</summary>
    private static async Task CargarDatosDemoAsync(
        AppDbContext db, IPasswordHasher<Usuario> hasher, IReloj reloj, ILogger logger, CancellationToken ct)
    {
        var vendedores = new[]
        {
            new Vendedor { Documento = "1010101010", Nombre = "Gabriel Vargas" },
            new Vendedor { Documento = "1020202020", Nombre = "Laura Gómez" },
            new Vendedor { Documento = "1030303030", Nombre = "Andrés Rojas" },
            new Vendedor { Documento = "1040404040", Nombre = "Camila Torres" },
            new Vendedor { Documento = "1050505050", Nombre = "Julián Herrera" },
        };

        foreach (var vendedor in vendedores)
        {
            var usuario = new Usuario { NombreUsuario = vendedor.Documento, ClaveHash = "", Rol = RolUsuario.Vendedor, Vendedor = vendedor };
            usuario.ClaveHash = hasher.HashPassword(usuario, ClaveDemoVendedores);
            db.Usuarios.Add(usuario);
        }

        var hoy = reloj.Hoy();
        var inicioMesActual = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioMesAnterior = inicioMesActual.AddMonths(-1);
        var aleatorio = new Random(2026);   // semilla fija: siempre los mismos datos

        // Gabriel Vargas: primera quincena del mes anterior = $2.500.000, igual al ejemplo del enunciado
        foreach (var (dia, valor) in new[] { (3, 1_200_000m), (8, 800_000m), (14, 500_000m) })
            db.Ventas.Add(new Venta { Vendedor = vendedores[0], Fecha = inicioMesAnterior.AddDays(dia - 1), Valor = valor });

        foreach (var vendedor in vendedores)
        {
            for (var fecha = inicioMesAnterior; fecha <= hoy; fecha = fecha.AddDays(1))
            {
                var esPrimeraQuincenaGabriel = vendedor == vendedores[0] && fecha < inicioMesAnterior.AddDays(15);
                if (esPrimeraQuincenaGabriel || fecha.DayOfWeek == DayOfWeek.Sunday || aleatorio.Next(3) == 0)
                    continue;

                var valor = aleatorio.Next(5, 45) * 10_000m;
                db.Ventas.Add(new Venta { Vendedor = vendedor, Fecha = fecha, Valor = valor });
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Datos de demostración cargados ({Cantidad} vendedores)", vendedores.Length);
    }
}
