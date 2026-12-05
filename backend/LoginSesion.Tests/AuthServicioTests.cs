using LoginSesion.Api.Modelos;
using LoginSesion.Api.Servicios;
using Microsoft.AspNetCore.Identity;

namespace LoginSesion.Tests;

public class AuthServicioTests
{
    private readonly RelojFalso _reloj = new();
    private readonly AuthServicio _servicio;

    public AuthServicioTests()
    {
        _servicio = new AuthServicio(new RepositorioFalso("ana", "Secreta1!"), new PasswordHasher<Usuario>(),
            Opciones.Crear(maxIntentos: 3, minutosBloqueo: 5), _reloj);
    }

    [Fact]
    public void Login_con_credenciales_correctas_es_exitoso()
    {
        var resultado = _servicio.ValidarCredenciales("ana", "Secreta1!");

        Assert.Equal(EstadoLogin.Exitoso, resultado.Estado);
        Assert.Equal("ana", resultado.Usuario!.NombreUsuario);
    }

    [Fact]
    public void Login_ignora_mayusculas_en_el_usuario()
    {
        Assert.Equal(EstadoLogin.Exitoso, _servicio.ValidarCredenciales("ANA", "Secreta1!").Estado);
    }

    [Fact]
    public void Contrasena_incorrecta_devuelve_intentos_restantes()
    {
        var resultado = _servicio.ValidarCredenciales("ana", "mala123");

        Assert.Equal(EstadoLogin.CredencialesInvalidas, resultado.Estado);
        Assert.Equal(2, resultado.IntentosRestantes);
        Assert.Null(resultado.Usuario);
    }

    [Fact]
    public void Usuario_inexistente_es_credencial_invalida()
    {
        Assert.Equal(EstadoLogin.CredencialesInvalidas, _servicio.ValidarCredenciales("nadie", "Secreta1!").Estado);
    }

    [Fact]
    public void Se_bloquea_tras_superar_los_intentos_y_rechaza_incluso_la_clave_correcta()
    {
        _servicio.ValidarCredenciales("ana", "mala1");
        _servicio.ValidarCredenciales("ana", "mala2");
        var tercero = _servicio.ValidarCredenciales("ana", "mala3");

        Assert.Equal(EstadoLogin.Bloqueado, tercero.Estado);
        Assert.Equal(EstadoLogin.Bloqueado, _servicio.ValidarCredenciales("ana", "Secreta1!").Estado);
    }

    [Fact]
    public void El_bloqueo_termina_despues_del_tiempo_configurado()
    {
        for (var i = 0; i < 3; i++)
            _servicio.ValidarCredenciales("ana", "mala");

        _reloj.Avanzar(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(1)));

        Assert.Equal(EstadoLogin.Exitoso, _servicio.ValidarCredenciales("ana", "Secreta1!").Estado);
    }

    [Fact]
    public void Un_login_exitoso_reinicia_el_contador_de_fallos()
    {
        _servicio.ValidarCredenciales("ana", "mala1");
        _servicio.ValidarCredenciales("ana", "mala2");
        _servicio.ValidarCredenciales("ana", "Secreta1!");

        var resultado = _servicio.ValidarCredenciales("ana", "mala3");

        Assert.Equal(EstadoLogin.CredencialesInvalidas, resultado.Estado);
        Assert.Equal(2, resultado.IntentosRestantes);
    }
}
