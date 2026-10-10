using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Caso de uso para obtener las estadísticas completas del usuario
/// <b>autenticado</b> (Fase 17, T17.5, decisión de diseño D2): las estadísticas
/// detalladas son de solo lectura para el propio usuario; la identidad sale del
/// token (<see cref="ICurrentUser"/>), nunca de un parámetro de ruta.
/// </summary>
public sealed class ObtenerEstadisticasUsuario
{
    private readonly IEstadisticasRepository _estadisticasRepo;
    private readonly ICurrentUser _usuarioActual;

    public ObtenerEstadisticasUsuario(
        IEstadisticasRepository estadisticasRepo,
        ICurrentUser usuarioActual)
    {
        _estadisticasRepo = estadisticasRepo;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<EstadisticasUsuarioDatos>> EjecutarAsync(
        CancellationToken ct = default)
    {
        if (_usuarioActual.IdUsuario is not int idUsuario)
        {
            return Result.Failure<EstadisticasUsuarioDatos>(new(
                ErrorCode.UsuarioNoAutenticado,
                "La solicitud no identifica al usuario autenticado."));
        }

        var estadisticas = await _estadisticasRepo.ObtenerEstadisticasUsuarioAsync(idUsuario, ct);

        if (estadisticas is null)
        {
            return Result.Failure<EstadisticasUsuarioDatos>(new(
                ErrorCode.EstadisticasNoEncontradas,
                "El usuario no tiene estadísticas registradas."));
        }

        return Result.Success(estadisticas);
    }
}