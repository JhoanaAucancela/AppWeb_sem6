namespace LoginSesion.Api.Seguridad;

public static class ClaimsSesion
{
    /// <summary>Claim con el Id de la sesión del servidor guardado dentro de la cookie cifrada.</summary>
    public const string IdSesion = "sid";
    public const string NombreCompleto = "nombre_completo";
}
