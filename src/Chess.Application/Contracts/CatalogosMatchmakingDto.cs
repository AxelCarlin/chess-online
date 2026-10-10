namespace Chess.Application.Contracts;

/// <summary>
/// Opción de catálogo simple (id + descripción) para poblar listas/selects en
/// el cliente (tipos y modalidades de partida).
/// </summary>
public sealed record OpcionCatalogoDto(int Id, string Descripcion);

/// <summary>
/// Configuración de partida lista para el cliente: tiempos en segundos y la
/// modalidad de tiempo a la que pertenece. El <c>Id</c> es la clave real que el
/// cliente debe enviar al solicitar emparejamiento — dos jugadores solo cruzan
/// si envían el mismo Id — por eso el catálogo lo canonicaliza.
/// </summary>
public sealed record ConfiguracionPartidaOpcionDto(
    int Id,
    int TiempoInicial,
    int Incremento,
    int IdModalidadTiempo,
    string ModalidadTiempo);

/// <summary>
/// Catálogos necesarios para construir una solicitud de emparejamiento sin
/// que el cliente cablee identificadores a mano.
/// </summary>
public sealed record CatalogosMatchmakingDto(
    IReadOnlyList<OpcionCatalogoDto> TiposPartida,
    IReadOnlyList<OpcionCatalogoDto> ModalidadesPartida,
    IReadOnlyList<ConfiguracionPartidaOpcionDto> Configuraciones);
