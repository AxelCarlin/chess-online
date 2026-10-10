using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Clasificacion;

/// <summary>
/// Caso de uso para actualizar la clasificación Elo después de una partida.
/// </summary>
/// <remarks>
/// Fase 0 (estabilización): el cuerpo conserva solo el control de idempotencia.
/// El cálculo Elo, la transacción con bloqueo pesimista, el empate y los límites
/// de rating se implementan en la Fase 16.
/// </remarks>
public sealed class ActualizarClasificacionPartida
{
    private readonly IClasificacionRepository _clasificacionRepo;

    public ActualizarClasificacionPartida(IClasificacionRepository clasificacionRepo)
    {
        _clasificacionRepo = clasificacionRepo;
    }

    public async Task<Result> EjecutarAsync(int idPartida, CancellationToken ct = default)
    {
        var yaProcesado = await _clasificacionRepo.ExisteHistorialParaPartidaAsync(idPartida, ct: ct);
        if (yaProcesado)
        {
            return Result.Failure(new(
                ErrorCode.ConflictoConcurrencia,
                "La clasificación ya fue actualizada para esta partida."));
        }

        throw new NotImplementedException(
            "La liquidación Elo (cálculo, transacción y empate) se implementa en la Fase 16.");
    }
}
