using LoginSesion.Api.Modelos;

namespace LoginSesion.Api.Servicios;

public enum EstadoLogin
{
    Exitoso,
    CredencialesInvalidas,
    Bloqueado
}

public record ResultadoLogin(
    EstadoLogin Estado,
    Usuario? Usuario = null,
    int IntentosRestantes = 0,
    DateTimeOffset? BloqueadoHasta = null);

public interface IAuthServicio
{
    ResultadoLogin ValidarCredenciales(string nombreUsuario, string contrasena);
}
