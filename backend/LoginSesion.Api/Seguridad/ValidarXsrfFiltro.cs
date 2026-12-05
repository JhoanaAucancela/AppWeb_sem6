using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LoginSesion.Api.Seguridad;

/// <summary>
/// Filtro global: toda petición que modifica estado (POST, PUT, PATCH, DELETE)
/// debe traer la cabecera X-XSRF-TOKEN válida; si no, responde 403.
/// </summary>
public class ValidarXsrfFiltro(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var metodo = contexto.HttpContext.Request.Method;
        if (HttpMethods.IsGet(metodo) || HttpMethods.IsHead(metodo) || HttpMethods.IsOptions(metodo))
            return;

        try
        {
            await antiforgery.ValidateRequestAsync(contexto.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            contexto.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Token XSRF inválido o ausente",
                Extensions = { ["codigo"] = "xsrf_invalido" }
            })
            { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
