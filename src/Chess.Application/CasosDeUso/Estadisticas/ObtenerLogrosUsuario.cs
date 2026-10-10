using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Caso de uso para obtener los logros (desbloqueados y en progreso) del
/// usuario autenticado.
/// </summary>
public sealed class ObtenerLogrosUsuario
{
    private readonly IEstadisticasRepository _estadisticasRepo;
    private readonly ICurrentUser _usuarioActual;

    public ObtenerLogrosUsuario(
        IEstadisticasRepository estadisticasRepo,
        ICurrentUser usuarioActual)
    {
        _estadisticasRepo = estadisticasRepo;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<List<LogroDatos>>> EjecutarAsync(
        CancellationToken ct = default)
    {
        if (_usuarioActual.IdUsuario is not int idUsuario)
        {
            return Result.Failure<List<LogroDatos>>(new(
                ErrorCode.UsuarioNoAutenticado,
                "La solicitud no identifica al usuario autenticado."));
        }

        var logros = await _estadisticasRepo.ObtenerLogrosAsync(idUsuario, ct).ConfigureAwait(false);
        return Result.Success(logros);
    }
}