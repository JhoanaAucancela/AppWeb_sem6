using LoginSesion.Api.Modelos;

namespace LoginSesion.Api.Servicios;

public interface ISesionAlmacen
{
    /// <summary>Crea una sesión nueva con un Id aleatorio.</summary>
    SesionActiva Crear(string nombreUsuario);

    /// <summary>Devuelve la sesión si existe y no ha expirado (y renueva su expiración).</summary>
    SesionActiva? ObtenerValida(string id);

    void Revocar(string id);
}
