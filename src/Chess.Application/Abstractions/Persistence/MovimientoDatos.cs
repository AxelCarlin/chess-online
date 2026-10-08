using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Jugada tal como la necesitan los casos de uso. La casilla se expresa por
/// nombre algebráico ("e2", "e4"); Infrastructure la mapeará a la tabla Casilla
/// cuando exista. <c>Notacion</c> es provisional: hasta que exista SAN se
/// guarda el UCI determinista del motor (decisión de Fase 6).
/// </summary>
public sealed record MovimientoDatos(
    int IdPartida,
    int Numero,
    string Notacion,
    string Fen,
    int IdUsuario,
    Color Color,
    TipoMovimiento TipoMovimiento,
    string CasillaOrigen,
    string CasillaDestino,
    PieceType? Promocion,
    DateTime? FechaMovimiento = null);