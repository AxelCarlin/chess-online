using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>Caso de uso para obtener las estadísticas completas de un usuario.</summary>
public sealed class ObtenerEstadisticasUsuario
{
    private readonly IEstadisticasRepository _estadisticasRepo;

    public ObtenerEstadisticasUsuario(IEstadisticasRepository estadisticasRepo)
    {
        _estadisticasRepo = estadisticasRepo;
    }

    public async Task<Result<EstadisticasUsuarioDatos>> EjecutarAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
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
