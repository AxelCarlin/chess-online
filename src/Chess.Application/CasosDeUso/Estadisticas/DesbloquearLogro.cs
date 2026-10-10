using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Caso de uso para desbloquear un logro. Verifica idempotencia y, en fases
/// posteriores, evalúa las condiciones del logro y lo persiste.
/// </summary>
/// <remarks>
/// Fase 0 (estabilización): solo se comprueba si el logro ya estaba
/// desbloqueado. La evaluación de condiciones y el registro en
/// <c>LogroUsuario</c> se implementan en la Fase 18.
/// </remarks>
public sealed class DesbloquearLogro
{
    private readonly IEstadisticasRepository _estadisticasRepo;

    public DesbloquearLogro(IEstadisticasRepository estadisticasRepo)
    {
        _estadisticasRepo = estadisticasRepo;
    }

    public async Task<Result> EjecutarAsync(
        int idUsuario,
        string tipoLogro,
        CancellationToken ct = default)
    {
        var yaDesbloqueado = await _estadisticasRepo.VerificarLogroAsync(idUsuario, tipoLogro, ct);
        if (yaDesbloqueado)
        {
            return Result.Failure(new(
                ErrorCode.LogroDuplicado,
                "Este logro ya fue desbloqueado previamente."));
        }

        throw new NotImplementedException(
            "La evaluación y el registro de logros se implementan en la Fase 18.");
    }
}
