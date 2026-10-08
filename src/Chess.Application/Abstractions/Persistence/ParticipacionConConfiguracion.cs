using Chess.Domain;

namespace Chess.Application.Abstractions.Persistence;

public sealed record ParticipacionConConfiguracion(
    PartidaDatos Partida,
    Color Color,
    ConfiguracionPartidaDatos? Configuracion);
