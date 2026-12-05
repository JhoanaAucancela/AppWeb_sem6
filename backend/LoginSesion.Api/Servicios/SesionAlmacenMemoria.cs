using System.Collections.Concurrent;
using System.Security.Cryptography;
using LoginSesion.Api.Configuracion;
using LoginSesion.Api.Modelos;
using Microsoft.Extensions.Options;

namespace LoginSesion.Api.Servicios;

/// <summary>
/// Almacén de sesiones en memoria con expiración deslizante.
/// Permite invalidar una sesión desde el servidor (logout real) aunque el navegador conserve la cookie.
/// </summary>
public class SesionAlmacenMemoria : ISesionAlmacen
{
    private readonly ConcurrentDictionary<string, SesionActiva> _sesiones = new();
    private readonly TimeProvider _reloj;
    private readonly TimeSpan _duracion;

    public SesionAlmacenMemoria(IOptions<OpcionesSesion> opciones, TimeProvider reloj)
    {
        _reloj = reloj;
        _duracion = TimeSpan.FromMinutes(opciones.Value.MinutosExpiracion);
    }

    public SesionActiva Crear(string nombreUsuario)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var sesion = new SesionActiva(id, nombreUsuario, _reloj.GetUtcNow().Add(_duracion));
        _sesiones[id] = sesion;
        return sesion;
    }

    public SesionActiva? ObtenerValida(string id)
    {
        if (!_sesiones.TryGetValue(id, out var sesion))
            return null;

        var ahora = _reloj.GetUtcNow();
        if (sesion.ExpiraEn <= ahora)
        {
            _sesiones.TryRemove(id, out _);
            return null;
        }

        var renovada = sesion with { ExpiraEn = ahora.Add(_duracion) };
        _sesiones[id] = renovada;
        return renovada;
    }

    public void Revocar(string id) => _sesiones.TryRemove(id, out _);
}
