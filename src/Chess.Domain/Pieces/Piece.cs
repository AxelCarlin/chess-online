namespace Chess.Domain;

/// <summary>
/// Pieza del dominio: combinación inmutable de tipo y color.
/// Value object con igualdad por valor.
/// </summary>
public sealed record Piece(PieceType Type, Color Color);