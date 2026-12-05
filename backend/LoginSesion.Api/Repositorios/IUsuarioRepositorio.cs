using LoginSesion.Api.Modelos;

namespace LoginSesion.Api.Repositorios;

public interface IUsuarioRepositorio
{
    Usuario? BuscarPorNombre(string nombreUsuario);
}
