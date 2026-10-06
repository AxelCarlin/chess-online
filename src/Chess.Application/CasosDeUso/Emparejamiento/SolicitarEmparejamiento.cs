using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record SolicitarEmparejamientoCommand(
    int IdUsuario,
    int IdTipoPartida,
    int IdModalidadPartida,
    int IdConfiguracionPartida);

/// <summary>
/// Encola una solicitud de emparejamiento. No permite solicitudes duplicadas
/// mientras exista una pendiente. El motor que cruza solicitudes y dispara la
/// creación de la partida es un componente posterior.
/// </summary>
public sealed class SolicitarEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly IUsuarioRepository _usuarios;

    public SolicitarEmparejamiento(IEmparejamientoRepository emparejamiento, IUsuarioRepository usuarios)
    {
        _emparejamiento = emparejamiento;
        _usuarios = usuarios;
    }

    public async Task<Result<SolicitudEmparejamientoEstadoDto>> EjecutarAsync(
        SolicitarEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var usuario = await _usuarios.BuscarPorIdAsync(cmd.IdUsuario, ct).ConfigureAwait(false);
        if (usuario is null)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.UsuarioInexistente,
                "El usuario no existe."));
        }

        var pendiente = await _emparejamiento.BuscarSolicitudPendienteAsync(cmd.IdUsuario, ct).ConfigureAwait(false);
        if (pendiente is not null)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.SolicitudDuplicada,
                "El usuario ya tiene una solicitud de emparejamiento pendiente."));
        }

        var fechaSolicitud = DateTime.UtcNow;
        var id = await _emparejamiento.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
            Id: 0,
            IdUsuario: cmd.IdUsuario,
            IdTipoPartida: cmd.IdTipoPartida,
            IdModalidadPartida: cmd.IdModalidadPartida,
            IdConfiguracionPartida: cmd.IdConfiguracionPartida,
            Estado: EstadoSolicitudEmparejamiento.Pendiente,
            FechaSolicitud: fechaSolicitud,
            FechaAtencion: null), ct).ConfigureAwait(false);

        return Result.Success(new SolicitudEmparejamientoEstadoDto(
            id,
            EstadoSolicitudEmparejamiento.Pendiente,
            fechaSolicitud,
            null,
            null));
    }
}