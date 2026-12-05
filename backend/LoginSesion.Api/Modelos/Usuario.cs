namespace LoginSesion.Api.Modelos;

public class Usuario
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Rol { get; set; } = "Usuario";

    /// <summary>Hash PBKDF2 generado con PasswordHasher (nunca la contraseña en texto plano).</summary>
    public string HashContrasena { get; set; } = string.Empty;
}
