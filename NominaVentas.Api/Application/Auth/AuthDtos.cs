namespace NominaVentas.Api.Application.Auth;

public sealed record LoginRequest(string Usuario, string Clave);

public sealed record UsuarioActualResponse(string Usuario, string Nombre, string Rol);
