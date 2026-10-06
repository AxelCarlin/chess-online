using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de solicitudes de emparejamiento y del emparejamiento resultante
/// sobre <c>SolicitudEmparejamiento</c>/<c>Emparejamiento</c>. El cruce de
/// solicitudes que crea el <c>Emparejamiento</c> y dispara la partida es un
/// componente posterior; aquí se leen y cancelan solicitudes y se consulta el
/// vínculo solicitud→partida.
/// </summary>
public sealed class EmparejamientoRepository : IEmparejamientoRepository
{
    private readonly ChessDbContext _db;

    public EmparejamientoRepository(ChessDbContext db) => _db = db;

    public async Task<SolicitudEmparejamientoDatos?> BuscarSolicitudPendienteAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        var entidad = await _db.SolicitudesEmparejamiento
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.IdUsuario == idUsuario && s.IdEstadoSolicitudEmparejamiento == (int)EstadoSolicitudEmparejamiento.Pendiente,
                ct)
            .ConfigureAwait(false);

        return entidad is null ? null : ASolicitudDatos(entidad);
    }

    public async Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudAsync(int idSolicitud, CancellationToken ct = default)
    {
        var entidad = await _db.SolicitudesEmparejamiento
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == idSolicitud, ct)
            .ConfigureAwait(false);

        return entidad is null ? null : ASolicitudDatos(entidad);
    }

    public async Task<int> AgregarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default)
    {
        // El solicitante firma su propia solicitud (IdUsuarioCrea) y la crea
        // como pendiente; el resto de la auditoría la administra el repositorio.
        var entidad = new SolicitudEmparejamientoEntity
        {
            IdUsuario = solicitud.IdUsuario,
            IdTipoPartida = solicitud.IdTipoPartida,
            IdModalidadPartida = solicitud.IdModalidadPartida,
            IdConfiguracionPartida = solicitud.IdConfiguracionPartida,
            IdEstadoSolicitudEmparejamiento = (int)solicitud.Estado,
            FechaSolicitud = solicitud.FechaSolicitud,
            FechaAtencion = solicitud.FechaAtencion,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = solicitud.IdUsuario,
        };

        _db.SolicitudesEmparejamiento.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    public async Task ActualizarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default)
    {
        var entidad = await _db.SolicitudesEmparejamiento
            .FirstAsync(s => s.Id == solicitud.Id, ct)
            .ConfigureAwait(false);

        entidad.IdEstadoSolicitudEmparejamiento = (int)solicitud.Estado;
        entidad.FechaAtencion = solicitud.FechaAtencion;
        entidad.FechaModificacion = DateTime.UtcNow;
        entidad.IdUsuarioModifica = solicitud.IdUsuario;

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<EmparejamientoDatos?> BuscarEmparejamientoPorSolicitudAsync(
        int idSolicitud,
        CancellationToken ct = default)
    {
        var entidad = await _db.Emparejamientos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                e => e.IdSolicitudEmparejamiento1 == idSolicitud || e.IdSolicitudEmparejamiento2 == idSolicitud,
                ct)
            .ConfigureAwait(false);

        // Un emparejamiento sin partida todavía no es útil para el cliente.
        return entidad?.IdPartida is { } idPartida
            ? new EmparejamientoDatos(idSolicitud, idPartida)
            : null;
    }

    private static SolicitudEmparejamientoDatos ASolicitudDatos(SolicitudEmparejamientoEntity e) =>
        new(
            e.Id,
            e.IdUsuario,
            e.IdTipoPartida,
            e.IdModalidadPartida,
            e.IdConfiguracionPartida,
            (EstadoSolicitudEmparejamiento)e.IdEstadoSolicitudEmparejamiento,
            e.FechaSolicitud,
            e.FechaAtencion);
}