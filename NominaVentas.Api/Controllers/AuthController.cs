using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NominaVentas.Api.Application.Auth;

namespace NominaVentas.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    public const string PoliticaLogin = "login";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticaLogin)]   // frena ataques de fuerza bruta
    [ProducesResponseType<UsuarioActualResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var principal = await authService.ValidarCredencialesAsync(request, ct);
        if (principal is null)
            return Problem(title: "Usuario o clave incorrectos.", statusCode: StatusCodes.Status401Unauthorized);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        return Ok(ACuenta(principal));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UsuarioActualResponse>(StatusCodes.Status200OK)]
    public ActionResult<UsuarioActualResponse> Me() => ACuenta(User);

    private static UsuarioActualResponse ACuenta(ClaimsPrincipal p) => new(
        p.FindFirstValue(ClaimTypes.Name) ?? "",
        p.FindFirstValue(ClaimTypes.GivenName) ?? "",
        p.FindFirstValue(ClaimTypes.Role) ?? "");
}
