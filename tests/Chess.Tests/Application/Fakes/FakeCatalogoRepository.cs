using Chess.Application.Abstractions.Persistence;

namespace Chess.Tests.Application.Fakes;

/// <summary>
/// Fake en memoria de <see cref="ICatalogoRepository"/>: devuelve un conjunto
/// fijo de catálogos y cuenta las llamadas.
/// </summary>
public sealed class FakeCatalogoRepository : ICatalogoRepository
{
    private readonly CatalogosMatchmakingDatos _datos;

    public FakeCatalogoRepository(CatalogosMatchmakingDatos? datos = null) =>
        _datos = datos ?? new CatalogosMatchmakingDatos(
            Array.Empty<OpcionCatalogoDatos>(),
            Array.Empty<OpcionCatalogoDatos>(),
            Array.Empty<ConfiguracionCatalogoDatos>());

    public int Llamadas { get; private set; }

    public Task<CatalogosMatchmakingDatos> ObtenerCatalogosMatchmakingAsync(CancellationToken ct = default)
    {
        Llamadas++;
        return Task.FromResult(_datos);
    }
}
