using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Application.Nomina;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Infrastructure.Data;

namespace NominaVentas.Tests.Infraestructura;

/// <summary>Reloj con fecha fija para probar reglas que dependen del día.</summary>
public sealed class RelojFijo(DateOnly hoy) : IReloj
{
    public DateOnly Fecha { get; set; } = hoy;
    public DateOnly Hoy() => Fecha;
}

/// <summary>Integración falsa: registra lo que se envió en lugar de escribir archivos.</summary>
public sealed class NominaIntegracionFalsa : INominaIntegracion
{
    public List<ResumenNominaResponse> Enviados { get; } = [];
    public bool Fallar { get; set; }

    public Task<string> EnviarAsync(ResumenNominaResponse resumen, CancellationToken ct)
    {
        if (Fallar) throw new IOException("Sistema de nómina no disponible");
        Enviados.Add(resumen);
        return Task.FromResult($"envio-{resumen.Anio}-{resumen.Mes}");
    }
}

public static class BaseDatosPrueba
{
    /// <summary>Base en memoria nueva y aislada por prueba, con la tabla de rangos del enunciado.</summary>
    public static AppDbContext Crear()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(opciones);
        db.Database.EnsureCreated();   // aplica HasData (rangos de comisión)
        return db;
    }

    public static Vendedor AgregarVendedor(this AppDbContext db, string documento, string nombre, bool activo = true)
    {
        var vendedor = new Vendedor { Documento = documento, Nombre = nombre, Activo = activo };
        db.Vendedores.Add(vendedor);
        db.SaveChanges();
        return vendedor;
    }

    public static void AgregarVenta(this AppDbContext db, Vendedor vendedor, DateOnly fecha, decimal valor)
    {
        db.Ventas.Add(new Venta { VendedorId = vendedor.Id, Fecha = fecha, Valor = valor });
        db.SaveChanges();
    }
}
