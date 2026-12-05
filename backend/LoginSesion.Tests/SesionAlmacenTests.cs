using LoginSesion.Api.Servicios;

namespace LoginSesion.Tests;

public class SesionAlmacenTests
{
    private readonly RelojFalso _reloj = new();
    private readonly SesionAlmacenMemoria _almacen;

    public SesionAlmacenTests()
    {
        _almacen = new SesionAlmacenMemoria(Opciones.Crear(minutosExpiracion: 10), _reloj);
    }

    [Fact]
    public void Cada_sesion_tiene_un_id_distinto()
    {
        Assert.NotEqual(_almacen.Crear("ana").Id, _almacen.Crear("ana").Id);
    }

    [Fact]
    public void Una_sesion_recien_creada_es_valida()
    {
        var sesion = _almacen.Crear("ana");

        Assert.NotNull(_almacen.ObtenerValida(sesion.Id));
    }

    [Fact]
    public void La_sesion_expira_si_no_hay_actividad()
    {
        var sesion = _almacen.Crear("ana");

        _reloj.Avanzar(TimeSpan.FromMinutes(11));

        Assert.Null(_almacen.ObtenerValida(sesion.Id));
    }

    [Fact]
    public void La_actividad_renueva_la_expiracion()
    {
        var sesion = _almacen.Crear("ana");

        _reloj.Avanzar(TimeSpan.FromMinutes(8));
        Assert.NotNull(_almacen.ObtenerValida(sesion.Id));
        _reloj.Avanzar(TimeSpan.FromMinutes(8));

        Assert.NotNull(_almacen.ObtenerValida(sesion.Id));
    }

    [Fact]
    public void Una_sesion_revocada_deja_de_ser_valida()
    {
        var sesion = _almacen.Crear("ana");

        _almacen.Revocar(sesion.Id);

        Assert.Null(_almacen.ObtenerValida(sesion.Id));
    }
}
