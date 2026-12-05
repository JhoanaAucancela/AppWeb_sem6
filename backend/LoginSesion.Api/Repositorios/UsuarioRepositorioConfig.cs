using LoginSesion.Api.Modelos;

namespace LoginSesion.Api.Repositorios;

/// <summary>
/// Repositorio de usuarios de demostración leídos de la sección "Usuarios" de la configuración.
/// Se puede reemplazar por uno con base de datos sin tocar el servicio (gracias a la interfaz + DI).
/// </summary>
public class UsuarioRepositorioConfig : IUsuarioRepositorio
{
    private readonly List<Usuario> _usuarios;

    public UsuarioRepositorioConfig(IConfiguration configuracion)
    {
        _usuarios = configuracion.GetSection("Usuarios").Get<List<Usuario>>() ?? [];
    }

    public Usuario? BuscarPorNombre(string nombreUsuario) =>
        _usuarios.FirstOrDefault(u =>
            string.Equals(u.NombreUsuario, nombreUsuario, StringComparison.OrdinalIgnoreCase));
}
