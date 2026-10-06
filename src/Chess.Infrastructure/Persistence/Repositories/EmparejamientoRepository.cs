using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de solicitudes de emparejamiento y del emparejamiento resultante
/// sobre <c>SolicitudEmparejamiento</c>/<c>Emparejamiento</c>. Las operaciones de
/// cruce (bloqueo de la solicitud propia y búsqueda de candidata) corren dentro
/// de la transacción que delimita el caso de uso y protegen la concurrencia con
/// bloqueo de filas (FOR UPDATE / FOR UPDATE SKIP LOCKED).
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

    public async Task<SolicitudEmparejamientoDatos?> BuscarUltimaSolicitudAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        var entidad = await _db.SolicitudesEmparejamiento
            .AsNoTracking()
            .Where(s => s.IdUsuario == idUsuario)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct)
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

    public async Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudParaEmparejarAsync(
        int idSolicitud,
        CancellationToken ct = default)
    {
        // SELECT … FOR UPDATE: bloquea la fila dentro de la transacción del cruce.
        // Un segundo cruce concurrente sobre la misma solicitud espera aquí y,
        // al despertar, observa el estado ya actualizado (Pendiente → Emparejada).
        var entidad = await _db.SolicitudesEmparejamiento
            .FromSqlInterpolated($"SELECT * FROM \"SolicitudEmparejamiento\" WHERE \"Id\" = {idSolicitud} FOR UPDATE")
            .AsNoTracking()
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        return entidad is null ? null : ASolicitudDatos(entidad);
    }

    public async Task<SolicitudEmparejamientoDatos?> BuscarSolicitudCompatiblePendienteAsync(
        int idSolicitud,
        int idUsuario,
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default)
    {
        // Candidata determinista: la solicitud pendiente más antigua de otro
        // usuario con la misma configuración de partida. FOR UPDATE SKIP LOCKED
        // omite filas que otra transacción esté consumiendo (no espera ni duplica).
        var entidad = await _db.SolicitudesEmparejamiento
            .FromSqlInterpolated($"""
                SELECT * FROM "SolicitudEmparejamiento"
                WHERE "IdEstadoSolicitudEmparejamiento" = {(int)EstadoSolicitudEmparejamiento.Pendiente}
                  AND "Estatus" = 1
                  AND "IdUsuario" <> {idUsuario}
                  AND "Id" <> {idSolicitud}
                  AND "IdTipoPartida" = {idTipoPartida}
                  AND "IdModalidadPartida" = {idModalidadPartida}
                  AND "IdConfiguracionPartida" = {idConfiguracionPartida}
                ORDER BY "FechaSolicitud" ASC, "Id" ASC
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        return entidad is null ? null : ASolicitudDatos(entidad);
    }

    public async Task<bool> ParametrosPartidaValidosAsync(
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default)
    {
        var tipoPartida = await _db.TiposPartida
            .AnyAsync(t => t.Id == idTipoPartida && t.Estatus == 1, ct).ConfigureAwait(false);
        var modalidadPartida = await _db.ModalidadesPartida
            .AnyAsync(m => m.Id == idModalidadPartida && m.Estatus == 1, ct).ConfigureAwait(false);
        var configuracion = await _db.ConfiguracionesPartida
            .AnyAsync(c => c.Id == idConfiguracionPartida && c.Estatus == 1, ct).ConfigureAwait(false);

        return tipoPartida && modalidadPartida && configuracion;
    }

    public async Task AgregarEmparejamientoAsync(
        EmparejamientoNuevoDatos emparejamiento,
        CancellationToken ct = default)
    {
        var entidad = new EmparejamientoEntity
        {
            IdSolicitudEmparejamiento1 = emparejamiento.IdSolicitud1,
            IdSolicitudEmparejamiento2 = emparejamiento.IdSolicitud2,
            IdPartida = emparejamiento.IdPartida,
            IdUsuarioCrea = emparejamiento.IdUsuarioCrea,
            FechaEmparejamiento = DateTime.UtcNow,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
        };

        _db.Emparejamientos.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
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