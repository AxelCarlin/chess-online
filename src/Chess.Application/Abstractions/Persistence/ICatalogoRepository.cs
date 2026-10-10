namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Lectura de catálogos de solo consulta. A diferencia de los repositorios de
/// escritura no participa de transacciones: son filas de referencia activas.
/// </summary>
public interface ICatalogoRepository
{
    /// <summary>Tipos, modalidades y configuraciones activas para el emparejamiento.</summary>
    Task<CatalogosMatchmakingDatos> ObtenerCatalogosMatchmakingAsync(CancellationToken ct = default);
}
