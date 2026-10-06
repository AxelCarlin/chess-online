using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Contracts;

/// <summary>
/// Estado de una partida visto por un usuario. <c>ColorDelUsuario</c> es null
/// cuando quien consulta no participa (o al crear la partida).
/// </summary>
public sealed record PartidaEstadoDto(
    int IdPartida,
    string Codigo,
    EstadoPartida Estado,
    ResultadoPartida? Resultado,
    MotivoFinalizacionPartida? Motivo,
    Color? ColorDelUsuario,
    Color Turno,
    string Fen,
    int HalfmoveClock,
    int FullmoveNumber,
    bool EsJaque,
    bool Terminada)
{
    /// <summary>
    /// Proyecta un tablero del motor (Chess.Domain) al estado de partida.
    /// El motor conserva la única representación de tablero; esta proyección
    /// solo reorganiza datos para API/cliente, no duplica reglas.
    /// </summary>
    public static PartidaEstadoDto DesdeTablero(
        Game tablero,
        int idPartida,
        string codigo,
        EstadoPartida estado,
        ResultadoPartida? resultado,
        MotivoFinalizacionPartida? motivo,
        Color? colorDelUsuario) =>
        new(
            idPartida,
            codigo,
            estado,
            resultado,
            motivo,
            colorDelUsuario,
            tablero.Position.ToMove,
            tablero.ToFen(),
            tablero.Position.HalfmoveClock,
            tablero.Position.FullmoveNumber,
            tablero.IsCheck,
            tablero.IsTerminated);
}