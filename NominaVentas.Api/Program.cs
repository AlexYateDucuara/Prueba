using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NominaVentas.Api.Api.Errores;
using NominaVentas.Api.Application.Auth;
using NominaVentas.Api.Application.Common;
using NominaVentas.Api.Application.Liquidaciones;
using NominaVentas.Api.Application.Nomina;
using NominaVentas.Api.Application.Vendedores;
using NominaVentas.Api.Application.Ventas;
using NominaVentas.Api.Controllers;
using NominaVentas.Api.Domain.Entities;
using NominaVentas.Api.Infrastructure.Data;
using NominaVentas.Api.Infrastructure.Integracion;
using NominaVentas.Api.Infrastructure.Tareas;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------- Configuración
builder.Services.Configure<NominaOptions>(builder.Configuration.GetSection(NominaOptions.Seccion));
builder.Services.Configure<SeguridadOptions>(builder.Configuration.GetSection(SeguridadOptions.Seccion));

// ---------------------------------------------------------------- Base de datos (PostgreSQL)
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
     .UseSnakeCaseNamingConvention());

// ---------------------------------------------------------------- Servicios de la aplicación
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IReloj, Reloj>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IVentaService, VentaService>();
builder.Services.AddScoped<IVendedorService, VendedorService>();
builder.Services.AddScoped<ILiquidacionService, LiquidacionService>();
builder.Services.AddScoped<INominaIntegracion, ArchivoCsvNominaIntegracion>();
builder.Services.AddHostedService<CierreMensualHostedService>();

// ---------------------------------------------------------------- Seguridad
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "nomina.auth";
        o.Cookie.HttpOnly = true;                         // JavaScript no puede leer la cookie
        o.Cookie.SameSite = SameSiteMode.Strict;          // protege contra CSRF
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;

        // Es una API: responder 401/403 en vez de redirigir a una página de login
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.PoliticaLogin, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// ---------------------------------------------------------------- API
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorGlobalExcepciones>();
builder.Services.AddOpenApi();

var app = builder.Build();

await DbInitializer.InicializarAsync(app.Services);

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // documento OpenAPI en /openapi/v1.json
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();                // index.html
app.UseStaticFiles();                 // HTML, CSS y JS de wwwroot
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Permite que las pruebas de integración usen WebApplicationFactory<Program>
public partial class Program;
