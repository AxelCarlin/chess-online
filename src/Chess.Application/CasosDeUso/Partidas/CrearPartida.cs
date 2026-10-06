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
    private readonly ITransaccionBaseDatos _transacciones;
    private readonly IRelojPartidaRepository? _relojes;

    public CrearPartida(
        IPartidaRepository partidas,
        IUsuarioRepository usuarios,
        ITransaccionBaseDatos transacciones,
        IRelojPartidaRepository? relojes = null)
    {
        _partidas = partidas;
        _usuarios = usuarios;
        _transacciones = transacciones;
        _relojes = relojes;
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

        var tablero = Game.Initial();

        // Partida + dos participantes: tres escrituras que se persisten de
        // forma atómica (sin partida huérfana si falla un participante).
        var dto = await _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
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

            EstadoRelojDto? relojEstado = null;
            if (_relojes is not null)
            {
                var config = await _partidas.BuscarConfiguracionPartidaAsync(cmd.IdConfiguracionPartida, ct).ConfigureAwait(false);
                if (config is not null)
                {
                    // 'ahora' demarca el inicio del reloj del bando Blanco (quien mueve primero).
                    var idReloj = await _relojes.AgregarAsync(
                        new RelojPartidaInicial(idPartida, config.TiempoInicial, config.Incremento, cmd.IdUsuarioCrea), ct).ConfigureAwait(false);
                    await _relojes.AgregarEventoAsync(idReloj,
                        new EventoRelojNuevo(cmd.IdUsuarioBlanco, (int)Catalogos.TipoEventoReloj.Iniciado, config.TiempoInicial, ahora), ct).ConfigureAwait(false);
                    relojEstado = new EstadoRelojDto(config.TiempoInicial, config.TiempoInicial, Color.White.ToString(), ahora);
                }
            }

            return PartidaEstadoDto.DesdeTablero(
                tablero,
                idPartida,
                codigo,
                EstadoPartida.EnCurso,
                resultado: null,
                motivo: null,
                colorDelUsuario: null) with
            {
                Reloj = relojEstado,
            };
        }, ct).ConfigureAwait(false);

        return Result.Success(dto);
    }

    /// <summary>Código corto legible. La unicidad la garantiza la BD (columna única).</summary>
    private static string GenerarCodigo() =>
        Convert.ToHexString(Guid.NewGuid().ToByteArray())[..8].ToLowerInvariant();
}