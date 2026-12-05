using System.Collections.Concurrent;
using LoginSesion.Api.Configuracion;
using LoginSesion.Api.Modelos;
using LoginSesion.Api.Repositorios;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace LoginSesion.Api.Servicios;

/// <summary>
/// Valida credenciales contra el repositorio y controla los reintentos:
/// tras N intentos fallidos el usuario queda bloqueado unos minutos.
/// </summary>
public class AuthServicio : IAuthServicio
{
    private record Intentos(int Fallidos, DateTimeOffset? BloqueadoHasta);

    private readonly IUsuarioRepositorio _repositorio;
    private readonly IPasswordHasher<Usuario> _hasher;
    private readonly TimeProvider _reloj;
    private readonly OpcionesSesion _opciones;
    private readonly ConcurrentDictionary<string, Intentos> _intentos = new(StringComparer.OrdinalIgnoreCase);

    public AuthServicio(IUsuarioRepositorio repositorio, IPasswordHasher<Usuario> hasher,
        IOptions<OpcionesSesion> opciones, TimeProvider reloj)
    {
        _repositorio = repositorio;
        _hasher = hasher;
        _reloj = reloj;
        _opciones = opciones.Value;
    }

    public ResultadoLogin ValidarCredenciales(string nombreUsuario, string contrasena)
    {
        var ahora = _reloj.GetUtcNow();
        var intentos = _intentos.GetValueOrDefault(nombreUsuario, new Intentos(0, null));

        if (intentos.BloqueadoHasta > ahora)
            return new ResultadoLogin(EstadoLogin.Bloqueado, BloqueadoHasta: intentos.BloqueadoHasta);

        if (intentos.BloqueadoHasta is not null)
            intentos = new Intentos(0, null); // el bloqueo ya terminó

        var usuario = _repositorio.BuscarPorNombre(nombreUsuario);
        var valido = usuario is not null &&
            _hasher.VerifyHashedPassword(usuario, usuario.HashContrasena, contrasena) != PasswordVerificationResult.Failed;

        if (valido)
        {
            _intentos.TryRemove(nombreUsuario, out _);
            return new ResultadoLogin(EstadoLogin.Exitoso, usuario);
        }

        // Se cuentan también los usuarios inexistentes para no revelar cuáles existen.
        var fallidos = intentos.Fallidos + 1;
        if (fallidos >= _opciones.MaxIntentosFallidos)
        {
            var hasta = ahora.AddMinutes(_opciones.MinutosBloqueo);
            _intentos[nombreUsuario] = new Intentos(fallidos, hasta);
            return new ResultadoLogin(EstadoLogin.Bloqueado, BloqueadoHasta: hasta);
        }

        _intentos[nombreUsuario] = new Intentos(fallidos, null);
        return new ResultadoLogin(EstadoLogin.CredencialesInvalidas,
            IntentosRestantes: _opciones.MaxIntentosFallidos - fallidos);
    }
}
