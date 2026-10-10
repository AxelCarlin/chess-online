using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>Caso de uso para obtener el ranking paginado por categoría/modalidad.</summary>
public sealed class ObtenerRankingCategoria
{
    private readonly IEstadisticasRepository _estadisticasRepo;

    public ObtenerRankingCategoria(IEstadisticasRepository estadisticasRepo)
    {
        _estadisticasRepo = estadisticasRepo;
    }

    public async Task<Result<(List<RankingCategoriaDatos> Items, int Total)>> EjecutarAsync(
        string tipo,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var resultado = await _estadisticasRepo.ObtenerRankingCategoriaAsync(tipo, page, pageSize, ct);
        return Result.Success(resultado);
    }
}
