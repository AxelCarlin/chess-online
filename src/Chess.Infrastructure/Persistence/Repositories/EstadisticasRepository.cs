using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio de estadísticas, rankings, historial y verificación de logros.
/// </summary>
/// <remarks>
/// Fase 0 (estabilización): solo se fija la forma del contrato. Las consultas se
/// implementan en la Fase 17 (estadísticas, ranking e historial reutilizando la
/// Fase 15) y en la Fase 18 (logros). Hasta entonces los métodos fallan de forma
/// explícita en lugar de devolver datos falsos.
/// </remarks>
public sealed class EstadisticasRepository : IEstadisticasRepository
{
    public Task<EstadisticasUsuarioDatos?> ObtenerEstadisticasUsuarioAsync(
        int idUsuario,
        CancellationToken ct = default)
        => throw new NotImplementedException(
            "Las estadísticas de usuario se implementan en la Fase 17.");

    public Task<(List<RankingCategoriaDatos> Items, int Total)> ObtenerRankingCategoriaAsync(
        string tipo,
        int page,
        int pageSize,
        CancellationToken ct = default)
        => throw new NotImplementedException(
            "El ranking por categoría se implementa en la Fase 17.");

    public Task<(List<HistorialPartidaDatos> Items, int Total)> ObtenerHistorialPartidasAsync(
        int idUsuario,
        int page,
        int pageSize,
        CancellationToken ct = default)
        => throw new NotImplementedException(
            "El historial se conecta en la Fase 17 reutilizando la Fase 15.");

    public Task<bool> VerificarLogroAsync(
        int idUsuario,
        string tipoLogro,
        CancellationToken ct = default)
        => throw new NotImplementedException(
            "La verificación de logros se implementa en la Fase 18.");
}
