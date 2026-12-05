namespace LoginSesion.Api.Modelos;

/// <summary>Sesión guardada en el servidor. La cookie solo transporta su Id.</summary>
public record SesionActiva(string Id, string NombreUsuario, DateTimeOffset ExpiraEn);
