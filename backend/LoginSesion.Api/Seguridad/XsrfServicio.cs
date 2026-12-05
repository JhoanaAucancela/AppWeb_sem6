using Microsoft.AspNetCore.Antiforgery;

namespace LoginSesion.Api.Seguridad;

/// <summary>
/// Emite el token XSRF siguiendo la convención de Angular:
/// cookie legible "XSRF-TOKEN" que el HttpClient copia en la cabecera "X-XSRF-TOKEN".
/// </summary>
public class XsrfServicio(IAntiforgery antiforgery)
{
    public const string NombreCookie = "XSRF-TOKEN";
    public const string NombreCabecera = "X-XSRF-TOKEN";

    public string Emitir(HttpContext contexto)
    {
        var tokens = antiforgery.GetAndStoreTokens(contexto);
        contexto.Response.Cookies.Append(NombreCookie, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false, // Angular debe poder leerla para copiarla en la cabecera
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
        return tokens.RequestToken!;
    }
}
