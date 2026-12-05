namespace LoginSesion.Api.Dtos;

/// <summary>Datos públicos de la sesión que se devuelven al cliente (sin información sensible).</summary>
public record UsuarioSesionDto(string NombreUsuario, string NombreCompleto, string Rol, DateTimeOffset ExpiraEn);
