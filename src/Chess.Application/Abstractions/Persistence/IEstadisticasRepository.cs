using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Repositorio de estadísticas, rankings y verificación de logros. La lectura
/// de las estadísticas se apoya en la proyección <c>EstadisticaJugador</c>
/// mantenida por la liquidación de partida (Fase 17); el historial de partidas
/// se sirve por <see cref="IPartidaRepository.ObtenerParticipacionesTerminadasPaginadasAsync"/>
/// (Fase 15), sin duplicar consultas. No crea tablas ni columnas.
/// </summary>
public interface IEstadisticasRepository
{
    /// <summary>
    /// Estadísticas completas del usuario (agregados de partidas, racha y
    /// logros), o <c>null</c> si el usuario no existe. Un usuario existente sin
    /// partidas devuelve un DTO con totales a cero (no es un error).
    /// </summary>
    Task<EstadisticasUsuarioDatos?> ObtenerEstadisticasUsuarioAsync(
        int idUsuario,
        CancellationToken ct = default);

    /// <summary>Ranking paginado por modalidad o sistema de clasificación.</summary>
    Task<(List<RankingCategoriaDatos> Items, int Total)> ObtenerRankingCategoriaAsync(
        string tipo,
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>
    /// Indica si el usuario ya tiene desbloqueado el logro indicado (comparado
    /// por <c>IdLogro</c>, no por texto libre).
    /// </summary>
    Task<bool> VerificarLogroAsync(
        int idUsuario,
        int idLogro,
        CancellationToken ct = default);

    /// <summary>Logros del usuario (desbloqueados y en progreso), para el
    /// endpoint <c>GET /api/logros</c>.</summary>
    Task<List<LogroDatos>> ObtenerLogrosAsync(
        int idUsuario,
        CancellationToken ct = default);

    /// <summary>
    /// Actualiza la racha de victorias consecutivas del jugador (Fase 18):
    /// suma uno si ganó (con su máximo histórico) o la reinicia a cero si
    /// perdió o empató. Upsert por <c>(IdUsuario, IdTipoRacha)</c>.
    /// </summary>
    Task ActualizarRachaVictoriasAsync(
        int idUsuario,
        bool gano,
        CancellationToken ct = default);

    /// <summary>
    /// Evalúa la <c>Meta</c> de cada logro activo contra el progreso del usuario
    /// (partidas jugadas, victorias y racha máxima) y persiste el avance en
    /// <c>LogroUsuario</c> (upsert idempotente por <c>(IdUsuario, IdLogro)</c>).
    /// El desbloqueo se registra una sola vez (<c>FechaObtencion</c>).
    /// </summary>
    Task AplicarLogrosAsync(
        int idUsuario,
        CancellationToken ct = default);

    /// <summary>
    /// Actualiza la proyección <c>EstadisticaJugador</c> tras la liquidación de
    /// una partida (ganadas/perdidas/tablas por jugador, según el resultado).
    /// Upsert idempotente por <c>IdUsuario</c>.
    /// </summary>
    /// <remarks>
    /// Debe invocarse dentro de la misma transacción de la liquidación Elo y
    /// <b>solo cuando</b> esa liquidación se aplicó (ver el retorno de
    /// <see cref="IClasificacionRepository.ActualizarDespuesDePartidaAsync"/>),
    /// para no contabilizar la partida dos veces.
    /// </remarks>
    Task ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoPartida resultado,
        CancellationToken ct = default);
}