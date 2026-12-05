using System.Security.Claims;
using LoginSesion.Api.Dtos;
using LoginSesion.Api.Seguridad;
using LoginSesion.Api.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoginSesion.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthServicio authServicio, ISesionAlmacen sesiones, XsrfServicio xsrf) : ControllerBase
{
    /// <summary>
    /// Entrega el token XSRF en la cookie XSRF-TOKEN (Angular lo pide al iniciar) y también en el cuerpo,
    /// para clientes como los archivos .http. CORS impide que otro sitio lea esta respuesta.
    /// </summary>
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf() => Ok(new { token = xsrf.Emitir(HttpContext) });

    /// <summary>Valida credenciales y crea una sesión nueva (regenerando la anterior si existía).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var resultado = authServicio.ValidarCredenciales(request.NombreUsuario.Trim(), request.Contrasena);

        switch (resultado.Estado)
        {
            case EstadoLogin.Bloqueado:
                var segundos = (int)Math.Ceiling((resultado.BloqueadoHasta!.Value - DateTimeOffset.UtcNow).TotalSeconds);
                Response.Headers.RetryAfter = Math.Max(segundos, 1).ToString();
                return Problem(statusCode: StatusCodes.Status429TooManyRequests,
                    title: "Demasiados intentos fallidos",
                    detail: $"Usuario bloqueado temporalmente. Intente de nuevo en {Math.Max(segundos, 1)} segundos.");

            case EstadoLogin.CredencialesInvalidas:
                var problema = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Usuario o contraseña incorrectos",
                    Extensions = { ["intentosRestantes"] = resultado.IntentosRestantes }
                };
                return Unauthorized(problema);
        }

        var usuario = resultado.Usuario!;

        // Regeneración de sesión: se invalida cualquier sesión previa de este navegador
        // y se emite una cookie con un Id de sesión completamente nuevo.
        var sesionAnterior = User.FindFirstValue(ClaimsSesion.IdSesion);
        if (sesionAnterior is not null)
            sesiones.Revocar(sesionAnterior);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        var sesion = sesiones.Crear(usuario.NombreUsuario);
        var identidad = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, usuario.NombreUsuario),
            new Claim(ClaimTypes.Role, usuario.Rol),
            new Claim(ClaimsSesion.NombreCompleto, usuario.NombreCompleto),
            new Claim(ClaimsSesion.IdSesion, sesion.Id)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identidad);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = false, ExpiresUtc = sesion.ExpiraEn });

        // El token XSRF va ligado a la identidad: se emite uno nuevo para el usuario autenticado.
        HttpContext.User = principal;
        xsrf.Emitir(HttpContext);

        return Ok(new UsuarioSesionDto(usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol, sesion.ExpiraEn));
    }

    /// <summary>Valida la sesión actual. Angular lo usa en el guard de rutas.</summary>
    [HttpGet("sesion")]
    [Authorize]
    public IActionResult Sesion()
    {
        var sesion = sesiones.ObtenerValida(User.FindFirstValue(ClaimsSesion.IdSesion)!);
        if (sesion is null)
            return Unauthorized();

        xsrf.Emitir(HttpContext);
        return Ok(new UsuarioSesionDto(
            User.Identity!.Name!,
            User.FindFirstValue(ClaimsSesion.NombreCompleto)!,
            User.FindFirstValue(ClaimTypes.Role)!,
            sesion.ExpiraEn));
    }

    /// <summary>Cierra la sesión en el servidor y borra la cookie.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        var idSesion = User.FindFirstValue(ClaimsSesion.IdSesion);
        if (idSesion is not null)
            sesiones.Revocar(idSesion);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity());
        xsrf.Emitir(HttpContext);
        return NoContent();
    }
}
