using LoginSesion.Api.Configuracion;
using LoginSesion.Api.Modelos;
using LoginSesion.Api.Repositorios;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace LoginSesion.Tests;

/// <summary>Reloj controlable para probar expiraciones y bloqueos sin esperar.</summary>
public class RelojFalso : TimeProvider
{
    public DateTimeOffset Ahora { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Ahora;

    public void Avanzar(TimeSpan tiempo) => Ahora = Ahora.Add(tiempo);
}

public class RepositorioFalso : IUsuarioRepositorio
{
    private readonly Usuario _usuario;

    public RepositorioFalso(string nombre, string contrasena)
    {
        _usuario = new Usuario { NombreUsuario = nombre, NombreCompleto = "Prueba", Rol = "Usuario" };
        _usuario.HashContrasena = new PasswordHasher<Usuario>().HashPassword(_usuario, contrasena);
    }

    public Usuario? BuscarPorNombre(string nombreUsuario) =>
        string.Equals(nombreUsuario, _usuario.NombreUsuario, StringComparison.OrdinalIgnoreCase) ? _usuario : null;
}

public static class Opciones
{
    public static IOptions<OpcionesSesion> Crear(int minutosExpiracion = 15, int maxIntentos = 3, int minutosBloqueo = 5) =>
        Options.Create(new OpcionesSesion
        {
            MinutosExpiracion = minutosExpiracion,
            MaxIntentosFallidos = maxIntentos,
            MinutosBloqueo = minutosBloqueo
        });
}
