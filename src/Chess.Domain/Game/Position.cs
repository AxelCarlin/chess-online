namespace Chess.Domain;

/// <summary>
/// Posición completa del ajedrez: tablero + turno + derechos de enroque +
/// destino de captura al paso + relojes de mitad-movimiento y jugada
/// completa (necesarios para FEN). Inmutable: cada jugada produce una
/// posición nueva.
/// </summary>
public sealed class Position
{
    public Board Board { get; }

    public Color ToMove { get; }

    public CastlingRights CastlingRights { get; }

    public Square? EnPassantTarget { get; }

    public int HalfmoveClock { get; }

    public int FullmoveNumber { get; }

    public Position(
        Board board,
        Color toMove,
        CastlingRights castlingRights,
        Square? enPassantTarget,
        int halfmoveClock,
        int fullmoveNumber)
    {
        Board = board ?? throw new ArgumentNullException(nameof(board));
        ToMove = toMove;
        CastlingRights = castlingRights;
        EnPassantTarget = enPassantTarget;
        HalfmoveClock = halfmoveClock;
        FullmoveNumber = fullmoveNumber;
    }

    /// <summary>
    /// Ejecuta una jugada sobre la posición y devuelve la posición resultante.
    /// La jugada debe ser legal: el motor genera y filtra las jugadas ANTES de
    /// pasarlas aquí (este método no re-verifica la legalidad).
    /// </summary>
    public Position Apply(Move move)
    {
        var board = Board.Clone();

        // Resolver la captura a partir del tablero (robusto incluso si la
        // metadata del movimiento no trae "Captured").
        var captured = move.IsEnPassant
            ? board.Get(new Square(move.To.File, move.From.Rank))
            : board.Get(move.To);

        board.Place(move.From, null);
        if (captured is not null)
        {
            var captureSquare = move.IsEnPassant
                ? new Square(move.To.File, move.From.Rank)
                : move.To;
            board.Place(captureSquare, null);
        }

        // Colocar la pieza movida (promoción cuando corresponda).
        var piece = move.Promotion is { } promotion
            ? new Piece(promotion, move.Piece.Color)
            : move.Piece;
        board.Place(move.To, piece);

        // Enroque: mover la torre.
        if (move.Castling is { } side)
            ApplyCastlingRook(board, move.Piece.Color, side);

        // Actualizar derechos de enroque.
        var rights = CastlingRights;
        if (move.Piece.Type == PieceType.King)
            rights = rights.Remove(move.Piece.Color);
        if (IsRookHomeSquare(move.From))
            rights = rights.Remove(move.Piece.Color, RookSideOf(move.From.File));
        if (captured is { Type: PieceType.Rook } && IsRookHomeSquare(move.To))
            rights = rights.Remove(captured.Color, RookSideOf(move.To.File));

        // Captura al paso: sólo inmediatamente después de un doble avance de peón.
        Square? enPassant = null;
        if (move.Piece.Type == PieceType.Pawn && Math.Abs(move.To.Rank - move.From.Rank) == 2)
            enPassant = new Square(move.From.File, (move.From.Rank + move.To.Rank) / 2);

        // Relojes FEN: halfmove resetea con peón/captura; fullmove avanza tras negras.
        var halfmove = move.Piece.Type == PieceType.Pawn || captured is not null
            ? 0
            : HalfmoveClock + 1;
        var fullmove = move.Piece.Color == Color.Black ? FullmoveNumber + 1 : FullmoveNumber;

        return new Position(board, move.Piece.Color.Opponent(), rights, enPassant, halfmove, fullmove);
    }

    private static void ApplyCastlingRook(Board board, Color color, CastlingSide side)
    {
        var rank = color == Color.White ? 1 : 8;
        var rookFrom = new Square(side == CastlingSide.KingSide ? SquareFile.H : SquareFile.A, rank);
        var rookTo = new Square(side == CastlingSide.KingSide ? SquareFile.F : SquareFile.D, rank);
        board.Place(rookFrom, null);
        board.Place(rookTo, new Piece(PieceType.Rook, color));
    }

    private static bool IsRookHomeSquare(Square square) =>
        square.Rank is 1 or 8 && square.File is SquareFile.A or SquareFile.H;

    private static CastlingSide RookSideOf(SquareFile file) =>
        file == SquareFile.A ? CastlingSide.QueenSide : CastlingSide.KingSide;
}