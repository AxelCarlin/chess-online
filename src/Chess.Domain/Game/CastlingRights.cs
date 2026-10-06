namespace Chess.Domain;

/// <summary>
/// Derechos de enroque del modelo FEN (KQkq).
/// Se pierden al mover el rey o una torre desde su casilla inicial, o al
/// capturar una torre contraria en su casilla inicial.
/// </summary>
[Flags]
public enum CastlingRights : byte
{
    None = 0,
    WhiteKingSide = 1,
    WhiteQueenSide = 2,
    BlackKingSide = 4,
    BlackQueenSide = 8,
}

public static class CastlingRightsExtensions
{
    public static CastlingRights KingSideRight(this CastlingRights rights, Color color) =>
        color == Color.White ? CastlingRights.WhiteKingSide : CastlingRights.BlackKingSide;

    public static CastlingRights QueenSideRight(this CastlingRights rights, Color color) =>
        color == Color.White ? CastlingRights.WhiteQueenSide : CastlingRights.BlackQueenSide;

    public static bool Has(this CastlingRights rights, Color color, CastlingSide side) =>
        side == CastlingSide.KingSide
            ? (rights & rights.KingSideRight(color)) != 0
            : (rights & rights.QueenSideRight(color)) != 0;

    public static CastlingRights Remove(this CastlingRights rights, Color color) =>
        rights & ~(rights.KingSideRight(color) | rights.QueenSideRight(color));

    public static CastlingRights Remove(this CastlingRights rights, Color color, CastlingSide side) =>
        rights & ~(side == CastlingSide.KingSide ? rights.KingSideRight(color) : rights.QueenSideRight(color));

    /// <summary>Cadena FEN: "KQkq", "Qkq", … o "-" si no hay derechos.</summary>
    public static string ToFen(this CastlingRights rights) => rights == CastlingRights.None
        ? "-"
        : string.Concat(
            (rights & CastlingRights.WhiteKingSide) != 0 ? "K" : string.Empty,
            (rights & CastlingRights.WhiteQueenSide) != 0 ? "Q" : string.Empty,
            (rights & CastlingRights.BlackKingSide) != 0 ? "k" : string.Empty,
            (rights & CastlingRights.BlackQueenSide) != 0 ? "q" : string.Empty);
}