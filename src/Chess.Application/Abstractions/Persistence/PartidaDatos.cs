using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>Partida tal como la necesitan los casos de uso (frontera de persistencia).</summary>
public sealed record PartidaDatos(
    int Id,
    string Codigo,
    int IdTipoPartida,
    int IdModalidadPartida,
    int IdConfiguracionPartida,
    EstadoPartida Estado,
    ResultadoPartida? Resultado,
    MotivoFinalizacionPartida? MotivoFinalizacion,
    DateTime? FechaInicio,
    DateTime? FechaFin,
    int IdUsuarioCrea);

/// <summary>Participante de una partida y su color.</summary>
public sealed record ParticipantePartidaDatos(int IdPartida, int IdUsuario, Color Color);

/// <summary>Partida + color con que participa un usuario (historial).</summary>
public sealed record ParticipacionPartidaDatos(PartidaDatos Partida, Color Color);