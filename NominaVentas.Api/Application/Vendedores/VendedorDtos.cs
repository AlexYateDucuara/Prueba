namespace NominaVentas.Api.Application.Vendedores;

public sealed record CrearVendedorRequest(string Documento, string Nombre, string Clave);

public sealed record CambiarEstadoRequest(bool Activo);

public sealed record CambiarClaveRequest(string Clave);

public sealed record VendedorResponse(int Id, string Documento, string Nombre, bool Activo);
