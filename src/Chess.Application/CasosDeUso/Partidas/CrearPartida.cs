using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record CrearPartidaCommand(
    int IdUsuarioBlanco,
    int IdUsuarioNegro,
    int IdTipoPartida,
    int IdModalidadPartida,
    int IdConfiguracionPartida,
    int IdUsuarioCrea);

/// <summary>
/// Crea e inicia una partida entre dos jugadores: partida en curso, dos
/// participantes (blanco/negro) y la posición inicial del motor. El código es
/// un identificador corto legible y único; la unicidad final la garantiza la
/// BD. El emparejamiento que invoca este caso de uso llega más adelante.
/// </summary>
public sealed class CrearPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IUsuarioRepository _usuarios;

    public CrearPartida(IPartidaRepository partidas, IUsuarioRepository usuarios)
    {
        _partidas = partidas;
        _usuarios = usuarios;
    }

    public async Task<Result<PartidaEstadoDto>> EjecutarAsync(
        CrearPartidaCommand cmd,
        CancellationToken ct = default)
    {
        if (cmd.IdUsuarioBlanco == cmd.IdUsuarioNegro)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.OperacionInvalida,
                "La partida requiere dos jugadores distintos."));
        }

        var blanco = await _usuarios.BuscarPorIdAsync(cmd.IdUsuarioBlanco, ct).ConfigureAwait(false);
        if (blanco is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.UsuarioInexistente,
                "El jugador de blancas no existe."));
        }

        var negro = await _usuarios.BuscarPorIdAsync(cmd.IdUsuarioNegro, ct).ConfigureAwait(false);
        if (negro is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.UsuarioInexistente,
                "El jugador de negras no existe."));
        }

        var ahora = DateTime.UtcNow;
        var codigo = GenerarCodigo();
        var idPartida = await _partidas.AgregarAsync(new PartidaDatos(
            Id: 0,
            Codigo: codigo,
            IdTipoPartida: cmd.IdTipoPartida,
            IdModalidadPartida: cmd.IdModalidadPartida,
            IdConfiguracionPartida: cmd.IdConfiguracionPartida,
            Estado: EstadoPartida.EnCurso,
            Resultado: null,
            MotivoFinalizacion: null,
            FechaInicio: ahora,
            FechaFin: null,
            IdUsuarioCrea: cmd.IdUsuarioCrea), ct).ConfigureAwait(false);

        await _partidas.AgregarParticipanteAsync(
            new ParticipantePartidaDatos(idPartida, cmd.IdUsuarioBlanco, Color.White), ct).ConfigureAwait(false);
        await _partidas.AgregarParticipanteAsync(
            new ParticipantePartidaDatos(idPartida, cmd.IdUsuarioNegro, Color.Black), ct).ConfigureAwait(false);

        var tablero = Game.Initial();
        return Result.Success(PartidaEstadoDto.DesdeTablero(
            tablero,
            idPartida,
            codigo,
            EstadoPartida.EnCurso,
            resultado: null,
            motivo: null,
            colorDelUsuario: null));
    }

    /// <summary>Código corto legible. La unicidad la garantiza la BD (columna única).</summary>
    private static string GenerarCodigo() =>
        Convert.ToHexString(Guid.NewGuid().ToByteArray())[..8].ToLowerInvariant();
}