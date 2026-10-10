using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Datos de soporte para los tests de integración: filas que el seed no crea
/// (configuraciones y usuarios de prueba) y limpieza en orden de FKs.
/// </summary>
internal static class PruebasDatos
{
    /// <summary>Sufijo único por ejecución (emails/códigos no colisionan entre runs).</summary>
    public static string SufijoUnico() => Guid.NewGuid().ToString("N")[..12];

    /// <summary>Código de partida único sin depender del caso de uso (formato 8 hex).</summary>
    public static string CodigoPartidaUnico() =>
        $"{Convert.ToHexString(Guid.NewGuid().ToByteArray())[..8].ToLowerInvariant()}";

    public static async Task<int> CrearUsuarioAsync(
        ChessDbContext db,
        string correo,
        CancellationToken ct = default)
    {
        var entidad = new UsuarioEntity
        {
            Nombre = "Usuario " + correo,
            Correo = correo,
            ContrasenaHash = $"hash-{correo}",
            IdEstadoUsuario = 1,
            IdUsuarioCrea = 1,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
        };

        db.Usuarios.Add(entidad);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    /// <summary>ConfiguracionPartida es dato de ejecución (no se seedea): se crea una fila válida.</summary>
    public static async Task<int> CrearConfiguracionAsync(
        ChessDbContext db,
        int tiempoInicial = 600,
        int incremento = 0,
        CancellationToken ct = default)
    {
        var entidad = new ConfiguracionPartidaEntity
        {
            TiempoInicial = tiempoInicial,
            Incremento = incremento,
            IdModalidadTiempo = 1,
            IdUsuarioCrea = 1,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
        };

        db.ConfiguracionesPartida.Add(entidad);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    /// <summary>
    /// Elimina las filas creadas por el test en orden de FKs: eventos de
    /// reloj → reloj → movimientos → emparejamientos → participantes →
    /// partida → solicitudes → configuraciones → usuarios. Cada lista
    /// es opcional.
    /// </summary>
    public static async Task LimpiarAsync(
        ChessDbContext db,
        int? idPartida = null,
        IEnumerable<int>? idsSolicitudes = null,
        IEnumerable<int>? idsUsuarios = null,
        IEnumerable<int>? idsConfiguraciones = null,
        CancellationToken ct = default)
    {
        if (idPartida is { } pid)
        {
            // El hub (Fase 14) inserta el evento "JugadorDesconectado" de forma
            // asíncrona cuando se cierra la última conexión de un participante en
            // una partida EnCurso. Ese insert puede aterrizar justo a mitad de
            // esta cascada (entre el borrado de EventosPartida y el de Partida) y
            // provocar una violación de FK 23503 al borrar la partida. Reintentamos
            // la cascada: en la siguiente vuelta la fila recién insertada también
            // se elimina. Solo se reintenta ante violación de clave foránea.
            for (var intento = 0; ; intento++)
            {
                try
                {
                    await db.EventosReloj
                        .Where(e => e.IdRelojPartidaNavigation.IdPartida == pid)
                        .ExecuteDeleteAsync(ct)
                        .ConfigureAwait(false);
                    await db.RelojesPartida.Where(r => r.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.Movimientos.Where(m => m.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.Emparejamientos.Where(e => e.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.ParticipantesPartida.Where(p => p.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.EventosPartida.Where(e => e.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.HistorialesClasificacion.Where(h => h.IdPartida == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    await db.Partidas.Where(p => p.Id == pid).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    break;
                }
                catch (Exception ex) when (EsViolacionClaveForanea(ex) && intento < 3)
                {
                    await Task.Delay(50, ct).ConfigureAwait(false);
                }
            }
        }

        if (idsSolicitudes is not null)
        {
            var lista = idsSolicitudes.ToArray();
            if (lista.Length > 0)
            {
                await db.Emparejamientos.Where(e => lista.Contains(e.IdSolicitudEmparejamiento1) || lista.Contains(e.IdSolicitudEmparejamiento2))
                    .ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.SolicitudesEmparejamiento.Where(s => lista.Contains(s.Id)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
            }
        }

        if (idsConfiguraciones is not null)
        {
            var lista = idsConfiguraciones.ToArray();
            if (lista.Length > 0)
            {
                await db.ConfiguracionesPartida.Where(c => lista.Contains(c.Id)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
            }
        }

        if (idsUsuarios is not null)
        {
            var lista = idsUsuarios.ToArray();
            if (lista.Length > 0)
            {
                // Dependientes de Usuario creados por la liquidación Elo (Fase 16)
                // y la proyección de estadísticas/rachas/logros (Fase 17-18).
                await db.EstadisticasJugador.Where(e => lista.Contains(e.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.RachasUsuario.Where(r => lista.Contains(r.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.LogrosUsuario.Where(lu => lista.Contains(lu.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.HistorialesClasificacion.Where(h => lista.Contains(h.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.ClasificacionesUsuario.Where(c => lista.Contains(c.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                // Sesiones de usuario (Ronda U): dependen de Usuario (IdUsuario/IdUsuarioCrea).
                await db.SesionesUsuario.Where(s => lista.Contains(s.IdUsuario)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                await db.Usuarios.Where(u => lista.Contains(u.Id)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Detecta una violación de clave foránea (PostgreSQL 23503) en la cadena de excepciones.</summary>
    private static bool EsViolacionClaveForanea(Exception ex)
    {
        for (var actual = ex; actual is not null; actual = actual.InnerException)
        {
            if (actual is PostgresException postgres && postgres.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                return true;
            }
        }

        return false;
    }
}