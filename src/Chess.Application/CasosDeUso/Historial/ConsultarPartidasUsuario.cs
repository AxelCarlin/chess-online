using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Historial;

public sealed record ConsultarPartidasUsuarioCommand(int IdUsuario);

/// <summary>
/// Historial de partidas del usuario (resumen por partida y su color). El
/// nombre del rival se deja pendiente: requiere unir con Usuario en la
/// persistencia y es un dato de presentación que la API puede pedir después.
/// </summary>
public sealed class ConsultarPartidasUsuario
{
    private readonly IPartidaRepository _partidas;

    public ConsultarPartidasUsuario(IPartidaRepository partidas)
    {
        _partidas = partidas;
    }

    public async Task<Result<IReadOnlyList<PartidaResumenDto>>> EjecutarAsync(
        ConsultarPartidasUsuarioCommand cmd,
        CancellationToken ct = default)
    {
        var participaciones = await _partidas
            .ObtenerParticipacionesPorUsuarioAsync(cmd.IdUsuario, ct).ConfigureAwait(false);

        return Result.Success<IReadOnlyList<PartidaResumenDto>>(participaciones
            .Select(p => new PartidaResumenDto(
                p.Partida.Id,
                p.Partida.Codigo,
                p.Partida.Estado,
                p.Partida.Resultado,
                p.Partida.FechaInicio,
                p.Partida.FechaFin,
                p.Color))
            .ToList());
    }
}