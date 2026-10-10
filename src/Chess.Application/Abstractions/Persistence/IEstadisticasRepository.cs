using Chess.Application.Contracts;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Repositorio de solo lectura para estadísticas, rankings e historial, y de
/// verificación de logros. Usa el esquema existente: no crea tablas ni columnas.
/// </summary>
public interface IEstadisticasRepository
{
    /// <summary>
    /// Estadísticas completas del usuario (agregados de partidas, rachas y
    /// logros), o <c>null</c> si el usuario no existe.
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

    /// <summary>Historial de partidas del usuario, paginado.</summary>
    Task<(List<HistorialPartidaDatos> Items, int Total)> ObtenerHistorialPartidasAsync(
        int idUsuario,
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>Indica si el usuario ya tiene desbloqueado el logro indicado.</summary>
    Task<bool> VerificarLogroAsync(
        int idUsuario,
        string tipoLogro,
        CancellationToken ct = default);
}
