namespace Chess.Domain;

/// <summary>
/// Jugada del dominio. Value object inmutable.
/// Representa origen, destino, la pieza que se mueve y el contexto:
/// captura (incluyendo al paso), enroque y promoción.
/// </summary>
public sealed record Move(
    Square From,
    Square To,
    Piece Piece,
    PieceType? Promotion = null,
    Piece? Captured = null,
    bool IsEnPassant = false,
    CastlingSide? Castling = null)
{
    /// <summary>Verdadero cuando la jugada captura una pieza (incluida al paso).</summary>
    public bool IsCapture => IsEnPassant || Captured is not null;

    /// <summary>
    /// Identificador corto determinista en notación UCI (p. ej. "e2e4",
    /// "e1g1", "e7e8q"). Suficiente para persistir o reproducir la jugada en
    /// fases posteriores. La notación algebraica completa se pospone.
    /// </summary>
    public string ToUci()
    {
        var suffix = Promotion switch
        {
            PieceType.Queen => "q",
            PieceType.Rook => "r",
            PieceType.Bishop => "b",
            PieceType.Knight => "n",
            _ => string.Empty,
        };
        return From.Name + To.Name + suffix;
    }

    public override string ToString() => ToUci();
}