namespace Chess.Application.Abstractions.Persistence;

/// <summary>Opción de catálogo (frontera de persistencia): id + descripción.</summary>
public sealed record OpcionCatalogoDatos(int Id, string Descripcion);

/// <summary>
/// Configuración de partida lista para poblar un selector: tiempos en segundos
/// y la modalidad de tiempo asociada. El <c>Id</c> ya es el representativo
/// (canónico) de su combinación tiempo/incremento/modalidad.
/// </summary>
public sealed record ConfiguracionCatalogoDatos(
    int Id,
    int TiempoInicial,
    int Incremento,
    int IdModalidadTiempo,
    string ModalidadTiempo);

/// <summary>Catálogos de emparejamiento tal como los entrega la persistencia.</summary>
public sealed record CatalogosMatchmakingDatos(
    IReadOnlyList<OpcionCatalogoDatos> TiposPartida,
    IReadOnlyList<OpcionCatalogoDatos> ModalidadesPartida,
    IReadOnlyList<ConfiguracionCatalogoDatos> Configuraciones);
