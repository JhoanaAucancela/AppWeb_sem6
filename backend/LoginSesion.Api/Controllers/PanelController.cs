using System.Security.Claims;
using LoginSesion.Api.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoginSesion.Api.Controllers;

/// <summary>Recursos protegidos de ejemplo.</summary>
[ApiController]
[Route("api/panel")]
[Authorize]
public class PanelController : ControllerBase
{
    /// <summary>Cualquier usuario con sesión válida (200); sin sesión responde 401.</summary>
    [HttpGet]
    public IActionResult Datos() => Ok(new
    {
        mensaje = $"Bienvenido {User.FindFirstValue(ClaimsSesion.NombreCompleto)}",
        hora = DateTimeOffset.Now
    });

    /// <summary>Solo rol Admin; un usuario autenticado sin ese rol recibe 403.</summary>
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult Admin() => Ok(new { mensaje = "Zona exclusiva de administradores" });
}
