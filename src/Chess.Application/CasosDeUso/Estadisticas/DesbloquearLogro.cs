using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Evalúa y persiste el progreso/desbloqueo de los logros de un usuario
/// (Fase 18, T18.4) a partir de su proyección de estadísticas y su racha.
/// Idempotente: el desbloqueo se registra una sola vez (<c>FechaObtencion</c>).
/// </summary>
public sealed class DesbloquearLogro
{
    private readonly IEstadisticasRepository _estadisticasRepo;

    public DesbloquearLogro(IEstadisticasRepository estadisticasRepo)
    {
        _estadisticasRepo = estadisticasRepo;
    }

    public async Task<Result> EjecutarAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        await _estadisticasRepo.AplicarLogrosAsync(idUsuario, ct).ConfigureAwait(false);
        return Result.Success();
    }
}