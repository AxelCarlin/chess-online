using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record SolicitarEmparejamientoCommand(
    int IdTipoPartida,
    int IdModalidadPartida,
    int IdConfiguracionPartida);

/// <summary>
/// Solicitud de emparejamiento del usuario autenticado: crea la solicitud
/// pendiente e intenta cruzarla de inmediato con un oponente compatible.
/// La identidad procede exclusivamente de <see cref="ICurrentUser"/> — el
/// cliente no puede especificar la solicitud de otro usuario.
/// </summary>
public sealed class SolicitarEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly IUsuarioRepository _usuarios;
    private readonly ICurrentUser _usuarioActual;
    private readonly EmparejarSolicitudes _emparejar;
    private readonly ITransaccionBaseDatos _transacciones;

    public SolicitarEmparejamiento(
        IEmparejamientoRepository emparejamiento,
        IUsuarioRepository usuarios,
        ICurrentUser usuarioActual,
        EmparejarSolicitudes emparejar,
        ITransaccionBaseDatos transacciones)
    {
        _emparejamiento = emparejamiento;
        _usuarios = usuarios;
        _usuarioActual = usuarioActual;
        _emparejar = emparejar;
        _transacciones = transacciones;
    }

    public async Task<Result<SolicitudEmparejamientoSolicitadaDto>> EjecutarAsync(
        SolicitarEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Debes iniciar sesión para solicitar emparejamiento."));
        }

        var usuario = await _usuarios.BuscarPorIdAsync(idUsuario.Value, ct).ConfigureAwait(false);
        if (usuario is null)
        {
            return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(new(
                ErrorCode.UsuarioInexistente,
                "El usuario autenticado no existe."));
        }

        if (usuario.IdEstadoUsuario != ParametrosAplicacion.IdEstadoUsuarioActivo)
        {
            return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(new(
                ErrorCode.UsuarioInactivo,
                "El usuario no está activo y no puede solicitar emparejamiento."));
        }

        // Una sola solicitud pendiente por usuario: cualquier pendiente existente
        // (mismas u otras configuraciones) bloquea una nueva. El cliente debe
        // cancelar la pendiente antes de volver a solicitar.
        var pendiente = await _emparejamiento.BuscarSolicitudPendienteAsync(idUsuario.Value, ct).ConfigureAwait(false);
        if (pendiente is not null)
        {
            return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(new(
                ErrorCode.SolicitudDuplicada,
                "Ya tienes una solicitud de emparejamiento pendiente; cancélala antes de solicitar otra."));
        }

        if (!await _emparejamiento.ParametrosPartidaValidosAsync(
                cmd.IdTipoPartida, cmd.IdModalidadPartida, cmd.IdConfiguracionPartida, ct).ConfigureAwait(false))
        {
            return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(new(
                ErrorCode.ParametrosPartidaInvalidos,
                "Tipo de partida, modalidad o configuración no válidos."));
        }

        // Única transacción: se inserta la solicitud y se intenta el cruce con un
        // oponente pendiente. Si el cruce falla, ambas operaciones se revierten.
        return await _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
            var fechaSolicitud = DateTime.UtcNow;
            var id = await _emparejamiento.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                Id: 0,
                IdUsuario: idUsuario.Value,
                IdTipoPartida: cmd.IdTipoPartida,
                IdModalidadPartida: cmd.IdModalidadPartida,
                IdConfiguracionPartida: cmd.IdConfiguracionPartida,
                Estado: EstadoSolicitudEmparejamiento.Pendiente,
                FechaSolicitud: fechaSolicitud,
                FechaAtencion: null), ct).ConfigureAwait(false);

            var resultado = await _emparejar.EjecutarAsync(id, ct).ConfigureAwait(false);
            if (resultado.IsFailure)
            {
                return Result.Failure<SolicitudEmparejamientoSolicitadaDto>(resultado.Error!.Value);
            }

            var cruce = resultado.Value!;
            var solicitud = new SolicitudEmparejamientoEstadoDto(
                id,
                EstadoSolicitudEmparejamiento.Pendiente,
                fechaSolicitud,
                null,
                null);

            if (!cruce.OponenteEncontrado)
            {
                // Queda pendiente en espera de un oponente.
                return Result.Success(new SolicitudEmparejamientoSolicitadaDto(solicitud, null));
            }

            var emparejada = solicitud with
            {
                Estado = EstadoSolicitudEmparejamiento.Emparejada,
                FechaAtencion = DateTime.UtcNow,
                IdPartida = cruce.IdPartida,
            };

            return Result.Success(new SolicitudEmparejamientoSolicitadaDto(
                emparejada,
                new EmparejamientoEncontradoDto(
                    cruce.IdPartida!.Value,
                    cruce.IdOponente!.Value,
                    cruce.ColorDelUsuario!.Value)));
        }, ct).ConfigureAwait(false);
    }
}