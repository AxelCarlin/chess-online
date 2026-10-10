using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Contracts;

/// <summary>
/// Estado calculado del reloj en el servidor. TiempoBlanco/TiempoNegro son los
/// segundos restantes <b>ya descontados para el color activo</b> hasta
/// <see cref="FechaServidor"/>; <see cref="ColorActivo"/> es el bando cuyo
/// reloj está corriendo (null cuando la partida terminó). Los clientes pueden
/// interpolar visualmente a partir de <see cref="FechaServidor"/>; la fuente
/// de verdad sigue siendo el servidor.
/// </summary>
public sealed record EstadoRelojDto(
    int TiempoBlancoRestante,
    int TiempoNegroRestante,
    string? ColorActivo,
    DateTime FechaServidor);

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
    bool Terminada,
    IReadOnlyList<string> MovimientosLegales,
    EstadoRelojDto? Reloj = null)
{
    /// <summary>
    /// Proyecta un tablero del motor (Chess.Domain) al estado de partida.
    /// El motor conserva la única representación de tablero; esta proyección
    /// solo reorganiza datos para API/cliente, no duplica reglas. La lista
    /// <c>MovimientosLegales</c> la genera el propio motor (UCI, p.ej. "e2e4" o
    /// "e7e8q") para que el cliente pinte los destinos sin calcular reglas.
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
            tablero.IsTerminated,
            tablero.GenerateLegalMoves().Select(m => m.ToUci()).ToArray());
}