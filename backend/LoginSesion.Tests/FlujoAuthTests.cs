using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LoginSesion.Tests;

/// <summary>Pruebas de integración: levantan la API en memoria y recorren el flujo HTTP completo.</summary>
public class FlujoAuthTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _fabrica = new();
    private readonly HttpClient _cliente;
    private string _tokenXsrf = string.Empty;

    public FlujoAuthTests()
    {
        // HTTPS para que el cliente guarde las cookies marcadas como Secure.
        _cliente = _fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
    }

    private async Task ObtenerXsrfAsync()
    {
        var respuesta = await _cliente.GetAsync("/api/auth/csrf");
        GuardarXsrf(respuesta);
    }

    private void GuardarXsrf(HttpResponseMessage respuesta)
    {
        var cookie = ObtenerSetCookie(respuesta, "XSRF-TOKEN");
        if (cookie is not null)
            _tokenXsrf = cookie.Split(';')[0].Split('=', 2)[1];
    }

    // La última coincidencia es la vigente (en el login antes va la cookie de borrado de la sesión anterior).
    private static string? ObtenerSetCookie(HttpResponseMessage respuesta, string nombre) =>
        respuesta.Headers.TryGetValues("Set-Cookie", out var valores)
            ? valores.LastOrDefault(v => v.StartsWith(nombre + "="))
            : null;

    private Task<HttpResponseMessage> PostAsync(string url, object? cuerpo = null, bool conXsrf = true)
    {
        var mensaje = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(cuerpo ?? new { }) };
        if (conXsrf)
            mensaje.Headers.Add("X-XSRF-TOKEN", _tokenXsrf);
        return _cliente.SendAsync(mensaje);
    }

    private async Task<HttpResponseMessage> LoginAsync(string usuario = "estudiante", string clave = "Clave123!")
    {
        var respuesta = await PostAsync("/api/auth/login", new { nombreUsuario = usuario, contrasena = clave });
        GuardarXsrf(respuesta);
        return respuesta;
    }

    [Fact]
    public async Task Ruta_protegida_sin_sesion_responde_401()
    {
        var respuesta = await _cliente.GetAsync("/api/panel");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_sin_token_xsrf_responde_403()
    {
        await ObtenerXsrfAsync();

        var respuesta = await PostAsync("/api/auth/login",
            new { nombreUsuario = "estudiante", contrasena = "Clave123!" }, conXsrf: false);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_con_datos_vacios_responde_400()
    {
        await ObtenerXsrfAsync();

        var respuesta = await PostAsync("/api/auth/login", new { nombreUsuario = "", contrasena = "" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_con_clave_incorrecta_responde_401_con_intentos_restantes()
    {
        await ObtenerXsrfAsync();

        var respuesta = await LoginAsync(clave: "incorrecta");
        var cuerpo = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Contains("intentosRestantes", cuerpo);
    }

    [Fact]
    public async Task Login_correcto_crea_cookie_httponly_secure_samesite()
    {
        await ObtenerXsrfAsync();

        var respuesta = await LoginAsync();
        var cookie = ObtenerSetCookie(respuesta, "LoginSesion.Auth")!.ToLowerInvariant();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Flujo_completo_login_sesion_logout()
    {
        await ObtenerXsrfAsync();
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync()).StatusCode);

        var sesion = await _cliente.GetAsync("/api/auth/sesion");
        Assert.Equal(HttpStatusCode.OK, sesion.StatusCode);
        Assert.Contains("estudiante", await sesion.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await _cliente.GetAsync("/api/panel")).StatusCode);

        var logout = await PostAsync("/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _cliente.GetAsync("/api/auth/sesion")).StatusCode);
    }

    [Fact]
    public async Task Cookie_robada_no_sirve_despues_del_logout()
    {
        await ObtenerXsrfAsync();
        var login = await LoginAsync();
        var cookieSesion = ObtenerSetCookie(login, "LoginSesion.Auth")!.Split(';')[0];
        await PostAsync("/api/auth/logout");

        // Se reenvía manualmente la cookie vieja: el servidor ya revocó la sesión.
        using var otroCliente = _fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/panel");
        peticion.Headers.Add("Cookie", cookieSesion);

        Assert.Equal(HttpStatusCode.Unauthorized, (await otroCliente.SendAsync(peticion)).StatusCode);
    }

    [Fact]
    public async Task Tras_perder_la_sesion_el_401_entrega_un_token_xsrf_valido_para_volver_a_entrar()
    {
        await ObtenerXsrfAsync();
        var login = await LoginAsync();
        var cookieSesion = ObtenerSetCookie(login, "LoginSesion.Auth")!.Split(';')[0];
        await PostAsync("/api/auth/logout");

        // Simula una sesión revocada/expirada: el navegador aún envía la cookie vieja.
        using var otroCliente = _fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/auth/sesion");
        peticion.Headers.Add("Cookie", cookieSesion);
        var respuesta = await otroCliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.NotNull(ObtenerSetCookie(respuesta, "XSRF-TOKEN"));
    }

    [Fact]
    public async Task Un_segundo_login_regenera_el_id_de_sesion()
    {
        await ObtenerXsrfAsync();
        var primera = ObtenerSetCookie(await LoginAsync(), "LoginSesion.Auth")!.Split(';')[0];
        var segunda = ObtenerSetCookie(await LoginAsync(), "LoginSesion.Auth")!.Split(';')[0];

        Assert.NotEqual(primera, segunda);
    }

    [Fact]
    public async Task Usuario_sin_rol_admin_recibe_403()
    {
        await ObtenerXsrfAsync();
        await LoginAsync();

        var respuesta = await _cliente.GetAsync("/api/panel/admin");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Usuario_admin_accede_a_zona_admin()
    {
        await ObtenerXsrfAsync();
        await LoginAsync("admin", "Admin123!");

        Assert.Equal(HttpStatusCode.OK, (await _cliente.GetAsync("/api/panel/admin")).StatusCode);
    }
}
