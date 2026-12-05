namespace LoginSesion.Api.Configuracion;

/// <summary>
/// Opciones de sesión leídas de la sección "Sesion" de appsettings.json
/// (se pueden sobrescribir con variables de entorno, p. ej. Sesion__MinutosExpiracion=1).
/// </summary>
public class OpcionesSesion
{
    public const string Seccion = "Sesion";

    public string NombreCookie { get; set; } = "LoginSesion.Auth";
    public int MinutosExpiracion { get; set; } = 15;
    public int MaxIntentosFallidos { get; set; } = 5;
    public int MinutosBloqueo { get; set; } = 5;
}
