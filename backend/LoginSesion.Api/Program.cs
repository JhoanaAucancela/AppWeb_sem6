using LoginSesion.Api.Configuracion;
using LoginSesion.Api.Modelos;
using LoginSesion.Api.Repositorios;
using LoginSesion.Api.Seguridad;
using LoginSesion.Api.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

var opcionesSesion = builder.Configuration.GetSection(OpcionesSesion.Seccion).Get<OpcionesSesion>() ?? new OpcionesSesion();
builder.Services.Configure<OpcionesSesion>(builder.Configuration.GetSection(OpcionesSesion.Seccion));

// ---- Capas (inyección de dependencias) ----
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IUsuarioRepositorio, UsuarioRepositorioConfig>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IAuthServicio, AuthServicio>();
builder.Services.AddSingleton<ISesionAlmacen, SesionAlmacenMemoria>();
builder.Services.AddScoped<XsrfServicio>();

// ---- Cookie de sesión ----
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = opcionesSesion.NombreCookie;
        opciones.Cookie.HttpOnly = true;                          // JavaScript no puede leerla (XSS)
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always; // solo por HTTPS
        opciones.Cookie.SameSite = SameSiteMode.Strict;           // no se envía desde otros sitios (CSRF)
        opciones.ExpireTimeSpan = TimeSpan.FromMinutes(opcionesSesion.MinutosExpiracion);
        opciones.SlidingExpiration = true;

        // Una API no redirige a una página de login: responde 401 / 403 en JSON.
        // Al 401 se adjunta un token XSRF nuevo (anónimo), porque el anterior estaba ligado a la sesión que ya no existe.
        opciones.Events.OnRedirectToLogin = contexto =>
        {
            contexto.HttpContext.RequestServices.GetRequiredService<XsrfServicio>().Emitir(contexto.HttpContext);
            return EscribirProblema(contexto.HttpContext, StatusCodes.Status401Unauthorized, "Sesión no válida o expirada");
        };
        opciones.Events.OnRedirectToAccessDenied = contexto =>
            EscribirProblema(contexto.HttpContext, StatusCodes.Status403Forbidden, "No tiene permisos para este recurso");

        // En cada petición se comprueba que la sesión siga viva en el servidor.
        opciones.Events.OnValidatePrincipal = async contexto =>
        {
            var almacen = contexto.HttpContext.RequestServices.GetRequiredService<ISesionAlmacen>();
            var idSesion = contexto.Principal?.FindFirst(ClaimsSesion.IdSesion)?.Value;
            if (idSesion is null || almacen.ObtenerValida(idSesion) is null)
            {
                contexto.RejectPrincipal();
                await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

// ---- Protección CSRF / XSRF ----
builder.Services.AddAntiforgery(opciones =>
{
    opciones.HeaderName = XsrfServicio.NombreCabecera;
    opciones.Cookie.Name = "LoginSesion.Antiforgery";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
});

// ---- CORS (solo si el front se sirve sin el proxy de Angular) ----
var origenes = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? [];
builder.Services.AddCors(opciones => opciones.AddDefaultPolicy(politica => politica
    .WithOrigins(origenes)
    .WithHeaders("Content-Type", XsrfServicio.NombreCabecera)
    .WithMethods("GET", "POST")
    .AllowCredentials()));

builder.Services.AddControllers(opciones => opciones.Filters.Add<ValidarXsrfFiltro>());
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler(); // errores no controlados => 500 en formato ProblemDetails
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.Use(async (contexto, siguiente) =>
{
    contexto.Response.Headers.XContentTypeOptions = "nosniff";
    await siguiente();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

static Task EscribirProblema(HttpContext contexto, int estado, string titulo)
{
    contexto.Response.StatusCode = estado;
    return contexto.Response.WriteAsJsonAsync(new ProblemDetails { Status = estado, Title = titulo },
        options: null, contentType: "application/problem+json");
}

public partial class Program;
