using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using NominaVentas.Api.Application.Auth;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Application.Vendedores;
using NominaVentas.Api.Application.Ventas;
using NominaVentas.Tests.Infraestructura;

namespace NominaVentas.Tests.Api;

/// <summary>Pruebas de punta a punta sobre la API HTTP: seguridad y flujo del negocio.</summary>
public class FlujoCompletoApiTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _app;

    public FlujoCompletoApiTests(AppFactory app) => _app = app;

    private HttpClient NuevoCliente() =>
        _app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, AllowAutoRedirect = false });

    private async Task<HttpClient> ClienteAdminAsync()
    {
        var cliente = NuevoCliente();
        var r = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", AppFactory.ClaveAdmin));
        r.EnsureSuccessStatusCode();
        return cliente;
    }

    private async Task<HttpClient> ClienteVendedorAsync(string documento, string nombre)
    {
        var admin = await ClienteAdminAsync();
        var creado = await admin.PostAsJsonAsync("/api/vendedores", new CrearVendedorRequest(documento, nombre, "ClaveSegura1"));
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);

        var cliente = NuevoCliente();
        var r = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(documento, "ClaveSegura1"));
        r.EnsureSuccessStatusCode();
        return cliente;
    }

    [Theory]
    [InlineData("/api/devengado")]
    [InlineData("/api/ventas")]
    [InlineData("/api/vendedores")]
    [InlineData("/api/nomina/2026/11")]
    public async Task SinSesion_Responde401(string ruta)
    {
        var r = await NuevoCliente().GetAsync(ruta);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task LoginConClaveErrada_Responde401()
    {
        var r = await NuevoCliente().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin", "incorrecta"));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Vendedor_NoPuedeEntrarAFuncionesDeAdministrador()
    {
        var vendedor = await ClienteVendedorAsync("3030303030", "Vendedor Curioso");

        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.GetAsync("/api/vendedores")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.PostAsync("/api/nomina/2026/11/cerrar", null)).StatusCode);
    }

    [Fact]
    public async Task VendedorInactivo_NoPuedeIngresar()
    {
        var admin = await ClienteAdminAsync();
        var creado = await (await admin.PostAsJsonAsync("/api/vendedores",
            new CrearVendedorRequest("4040404040", "Retirado", "ClaveSegura1"))).Content.ReadFromJsonAsync<VendedorResponse>();
        await admin.PatchAsJsonAsync($"/api/vendedores/{creado!.Id}/estado", new CambiarEstadoRequest(false));

        var r = await NuevoCliente().PostAsJsonAsync("/api/auth/login", new LoginRequest("4040404040", "ClaveSegura1"));
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Flujo_RegistrarVentas_ConsultarDevengado_CerrarMes()
    {
        var vendedor = await ClienteVendedorAsync("1010101010", "Gabriel Vargas");

        // 1. El vendedor reporta sus ventas diarias de noviembre
        foreach (var (dia, valor) in new[] { (3, 1_200_000m), (8, 800_000m), (14, 500_000m) })
        {
            var r = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(new DateOnly(2026, 11, dia), valor));
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        }

        // 2. Consulta inmediatamente su devengado
        var devengado = await vendedor.GetFromJsonAsync<DevengadoResponse>("/api/devengado?anio=2026&mes=11");
        Assert.Equal(600_000m, devengado!.Quincenas[0].Devengado.Total);
        Assert.Equal(390_000m, devengado.Quincenas[0].Devengado.SalarioBasico);

        // 3. Terminado el mes, el administrador cierra y se envía a nómina
        var admin = await ClienteAdminAsync();
        var cierre = await admin.PostAsync("/api/nomina/2026/11/cerrar", null);
        Assert.Equal(HttpStatusCode.OK, cierre.StatusCode);
        var resumen = await cierre.Content.ReadFromJsonAsync<ResumenNominaResponse>();
        Assert.Equal("INTEGRADO", resumen!.Estado);
        Assert.Contains(resumen.Vendedores, v => v.Documento == "1010101010" && v.Pagar.Total == 600_000m);

        // 4. El mes cerrado ya no acepta ventas
        var tardia = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(new DateOnly(2026, 11, 30), 1m));
        Assert.Equal(HttpStatusCode.Conflict, tardia.StatusCode);

        // 5. El archivo para nómina se puede descargar
        var csv = await admin.GetStringAsync("/api/nomina/2026/11/csv");
        Assert.Contains("1010101010;Gabriel Vargas;2500000.00;390000.00;120000.00;90000.00;600000.00", csv);
    }

    [Fact]
    public async Task VentaInvalida_DevuelveMensajeClaro()
    {
        var vendedor = await ClienteVendedorAsync("5050505050", "Vendedor Prueba");

        var r = await vendedor.PostAsJsonAsync("/api/ventas", new RegistrarVentaRequest(new DateOnly(2026, 12, 2), -10m));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("mayor a cero", await r.Content.ReadAsStringAsync());
    }
}
