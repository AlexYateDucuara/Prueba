namespace NominaVentas.Api.Application.Common;

/// <summary>Sección "Nomina" de appsettings.json.</summary>
public sealed class NominaOptions
{
    public const string Seccion = "Nomina";

    public string ZonaHoraria { get; set; } = "America/Bogota";
    public bool CierreAutomatico { get; set; } = true;
    public int DiasGraciaCierre { get; set; } = 1;
    public int IntervaloRevisionMinutos { get; set; } = 60;
    public string CarpetaIntegracion { get; set; } = "integracion-nomina";
}

/// <summary>Sección "Seguridad" de appsettings.json.</summary>
public sealed class SeguridadOptions
{
    public const string Seccion = "Seguridad";

    public string UsuarioAdmin { get; set; } = "admin";
    public string? ClaveAdminInicial { get; set; }
    public bool CargarDatosDemo { get; set; }
}
