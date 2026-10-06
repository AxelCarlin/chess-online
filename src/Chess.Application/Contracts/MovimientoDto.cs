using Chess.Domain;

namespace Chess.Application.Contracts;

/// <summary>
/// Movimiento para replay y estado por número. <c>Notacion</c> es provisional
/// (UCI del motor) hasta que exista notación algebraica; <c>Fen</c> es el
/// estado resultante de la jugada, según la decisión de Fase 6. No se crea
/// una segunda representación de tablero: el FEN es la única fuente.
/// </summary>
public sealed record MovimientoDto(
    int Numero,
    string Notacion,
    string Fen,
    int IdUsuario,
    Color Color);