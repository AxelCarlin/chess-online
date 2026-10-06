namespace Chess.Domain;

/// <summary>
/// Motor de reglas del ajedrez. Genera jugadas pseudo-legales, las filtra a
/// jugadas legales (no dejan el propio rey en jaque) y detecta ataques.
/// El backend del proyecto es la autoridad de reglas; el frontend sólo
/// refleja sus resultados.
/// </summary>
public static class MoveGenerator
{
    private static readonly (int DFile, int DRank)[] KnightOffsets =
    {
        (1, 2), (2, 1), (-1, 2), (-2, 1),
        (1, -2), (2, -1), (-1, -2), (-2, -1),
    };

    private static readonly (int DFile, int DRank)[] KingOffsets =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1),
    };

    private static readonly (int DFile, int DRank)[] DiagonalOffsets =
    {
        (1, 1), (1, -1), (-1, 1), (-1, -1),
    };

    private static readonly (int DFile, int DRank)[] OrthogonalOffsets =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1),
    };

    private static readonly (int DFile, int DRank)[] QueenOffsets =
        DiagonalOffsets.Concat(OrthogonalOffsets).ToArray();

    private static readonly int[] PawnDiagonalFiles = { -1, 1 };

    /// <summary>Jugadas legales (orden estable: por origen, destino y promoción).</summary>
    public static IReadOnlyList<Move> GenerateLegalMoves(Position position)
    {
        var legal = new List<Move>();
        foreach (var move in GeneratePseudoLegalMoves(position))
        {
            var after = position.Apply(move);
            var kingAfter = after.Board.FindKing(move.Piece.Color);
            if (!IsSquareAttacked(after.Board, kingAfter, move.Piece.Color.Opponent()))
                legal.Add(move);
        }

        return legal
            .OrderBy(m => m.From.FenIndex)
            .ThenBy(m => m.To.FenIndex)
            .ThenBy(m => m.Promotion)
            .ToList();
    }

    /// <summary>Jugadas pseudo-legales: patrones de piezas sin filtrar jaque propio.</summary>
    public static IReadOnlyList<Move> GeneratePseudoLegalMoves(Position position)
    {
        var moves = new List<Move>();
        var board = position.Board;

        foreach (var from in Square.All)
        {
            var piece = board.Get(from);
            if (piece is null || piece.Color != position.ToMove)
                continue;

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    GeneratePawnMoves(position, from, piece, moves);
                    break;
                case PieceType.Knight:
                    GenerateKnightMoves(board, from, piece, moves);
                    break;
                case PieceType.Bishop:
                    GenerateSlidingMoves(board, from, piece, moves, DiagonalOffsets);
                    break;
                case PieceType.Rook:
                    GenerateSlidingMoves(board, from, piece, moves, OrthogonalOffsets);
                    break;
                case PieceType.Queen:
                    GenerateSlidingMoves(board, from, piece, moves, QueenOffsets);
                    break;
                case PieceType.King:
                    GenerateKingMoves(board, from, piece, moves);
                    GenerateCastlingMoves(position, from, piece, moves);
                    break;
            }
        }

        return moves;
    }

    public static bool IsInCheck(Position position, Color side) =>
        IsSquareAttacked(position.Board, position.Board.FindKing(side), side.Opponent());

    /// <summary>
    /// Detección inversa de ataque: ¿"square" está atacada por alguna pieza
    /// de color <paramref name="by"/>? Pares directos, caballos, rey y
    /// deslizantes.
    /// </summary>
    public static bool IsSquareAttacked(Board board, Square square, Color by)
    {
        // Peones: un peón de `by` que amenaza ésta casilla está una fila detrás.
        var pawnRank = by == Color.White ? square.Rank - 1 : square.Rank + 1;
        if (pawnRank is >= 1 and <= 8)
        {
            var leftFile = (int)square.File - 1;
            var rightFile = (int)square.File + 1;
            if (leftFile >= 1 && board.Get(new Square((SquareFile)leftFile, pawnRank)) is { Type: PieceType.Pawn, Color: var lp } && lp == by)
                return true;
            if (rightFile <= 8 && board.Get(new Square((SquareFile)rightFile, pawnRank)) is { Type: PieceType.Pawn, Color: var rp } && rp == by)
                return true;
        }

        foreach (var (df, dr) in KnightOffsets)
        {
            if (TryTarget(square, df, dr, out var knightTarget)
                && board.Get(knightTarget) is { Type: PieceType.Knight, Color: var nc } && nc == by)
                return true;
        }

        foreach (var (df, dr) in KingOffsets)
        {
            if (TryTarget(square, df, dr, out var kingTarget)
                && board.Get(kingTarget) is { Type: PieceType.King, Color: var kc } && kc == by)
                return true;
        }

        if (RayAttack(board, square, by, DiagonalOffsets, PieceType.Bishop, PieceType.Queen))
            return true;
        if (RayAttack(board, square, by, OrthogonalOffsets, PieceType.Rook, PieceType.Queen))
            return true;

        return false;
    }

    private static void GeneratePawnMoves(Position position, Square from, Piece piece, List<Move> moves)
    {
        var d = piece.Color == Color.White ? 1 : -1;
        var promotionRank = piece.Color == Color.White ? 8 : 1;

        // Un peón en la fila de promoción no tiene jugadas: ningún tablero
        // válido lo contiene (ya habría sido promovido). La guarda evita
        // excepciones con FEN artificiales.
        if (from.Rank == promotionRank)
            return;

        var board = position.Board;
        var startRank = piece.Color == Color.White ? 2 : 7;

        var forward = new Square(from.File, from.Rank + d);
        if (board.Get(forward) is null)
        {
            AddPawnMove(from, forward, piece, null, false, moves, from.Rank == promotionRank - d);
            if (from.Rank == startRank)
            {
                var doublePush = new Square(from.File, from.Rank + 2 * d);
                if (board.Get(doublePush) is null)
                    moves.Add(new Move(from, doublePush, piece));
            }
        }

        foreach (var df in PawnDiagonalFiles)
        {
            var targetFile = (int)from.File + df;
            if (targetFile is < 1 or > 8)
                continue;

            var target = new Square((SquareFile)targetFile, from.Rank + d);
            var occupant = board.Get(target);
            if (occupant is not null)
            {
                if (occupant.Color != piece.Color)
                    AddPawnMove(from, target, piece, occupant, false, moves, from.Rank == promotionRank - d);
            }
            else if (position.EnPassantTarget == target)
            {
                // El peón capturado al paso está en la misma fila que el origen.
                var capturedPawn = board.Get(new Square(target.File, from.Rank));
                moves.Add(new Move(from, target, piece, Captured: capturedPawn, IsEnPassant: true));
            }
        }
    }

    private static void AddPawnMove(
        Square from,
        Square to,
        Piece piece,
        Piece? captured,
        bool isEnPassant,
        List<Move> moves,
        bool isPromotionRank)
    {
        if (!isPromotionRank)
        {
            moves.Add(new Move(from, to, piece, Captured: captured, IsEnPassant: isEnPassant));
            return;
        }

        moves.Add(new Move(from, to, piece, Promotion: PieceType.Queen, Captured: captured, IsEnPassant: isEnPassant));
        moves.Add(new Move(from, to, piece, Promotion: PieceType.Rook, Captured: captured, IsEnPassant: isEnPassant));
        moves.Add(new Move(from, to, piece, Promotion: PieceType.Bishop, Captured: captured, IsEnPassant: isEnPassant));
        moves.Add(new Move(from, to, piece, Promotion: PieceType.Knight, Captured: captured, IsEnPassant: isEnPassant));
    }

    private static void GenerateKnightMoves(Board board, Square from, Piece piece, List<Move> moves)
    {
        foreach (var (df, dr) in KnightOffsets)
        {
            if (!TryTarget(from, df, dr, out var target))
                continue;
            var occupant = board.Get(target);
            if (occupant is null || occupant.Color != piece.Color)
                moves.Add(new Move(from, target, piece, Captured: occupant));
        }
    }

    private static void GenerateSlidingMoves(
        Board board,
        Square from,
        Piece piece,
        List<Move> moves,
        IEnumerable<(int DFile, int DRank)> offsets)
    {
        foreach (var (df, dr) in offsets)
        {
            for (var step = 1; ; step++)
            {
                if (!TryTarget(from, df * step, dr * step, out var target))
                    break;
                var occupant = board.Get(target);
                if (occupant is null)
                {
                    moves.Add(new Move(from, target, piece));
                }
                else
                {
                    if (occupant.Color != piece.Color)
                        moves.Add(new Move(from, target, piece, Captured: occupant));
                    break;
                }
            }
        }
    }

    private static void GenerateKingMoves(Board board, Square from, Piece piece, List<Move> moves)
    {
        foreach (var (df, dr) in KingOffsets)
        {
            if (!TryTarget(from, df, dr, out var target))
                continue;
            var occupant = board.Get(target);
            if (occupant is null || occupant.Color != piece.Color)
                moves.Add(new Move(from, target, piece, Captured: occupant));
        }
    }

    private static void GenerateCastlingMoves(Position position, Square from, Piece king, List<Move> moves)
    {
        var rank = king.Color == Color.White ? 1 : 8;
        if (from.File != SquareFile.E || from.Rank != rank)
            return;

        var opponent = king.Color.Opponent();

        // Enroque corto (rey -> g, torre h -> f).
        if (position.CastlingRights.Has(king.Color, CastlingSide.KingSide))
        {
            var f = new Square(SquareFile.F, rank);
            var g = new Square(SquareFile.G, rank);
            if (position.Board.Get(f) is null
                && position.Board.Get(g) is null
                && position.Board.Get(new Square(SquareFile.H, rank)) is { Type: PieceType.Rook, Color: var rookColor } && rookColor == king.Color
                && !IsSquareAttacked(position.Board, from, opponent)
                && !IsSquareAttacked(position.Board, f, opponent)
                && !IsSquareAttacked(position.Board, g, opponent))
            {
                moves.Add(new Move(from, g, king, Castling: CastlingSide.KingSide));
            }
        }

        // Enroque largo (rey -> c, torre a -> d). La casilla b puede estar atacada.
        if (position.CastlingRights.Has(king.Color, CastlingSide.QueenSide))
        {
            var b = new Square(SquareFile.B, rank);
            var c = new Square(SquareFile.C, rank);
            var d = new Square(SquareFile.D, rank);
            if (position.Board.Get(b) is null
                && position.Board.Get(c) is null
                && position.Board.Get(d) is null
                && position.Board.Get(new Square(SquareFile.A, rank)) is { Type: PieceType.Rook, Color: var rookColor } && rookColor == king.Color
                && !IsSquareAttacked(position.Board, from, opponent)
                && !IsSquareAttacked(position.Board, c, opponent)
                && !IsSquareAttacked(position.Board, d, opponent))
            {
                moves.Add(new Move(from, c, king, Castling: CastlingSide.QueenSide));
            }
        }
    }

    private static bool RayAttack(
        Board board,
        Square square,
        Color by,
        IEnumerable<(int DFile, int DRank)> offsets,
        PieceType linePiece,
        PieceType queenType)
    {
        foreach (var (df, dr) in offsets)
        {
            for (var step = 1; ; step++)
            {
                if (!TryTarget(square, df * step, dr * step, out var target))
                    break;
                var piece = board.Get(target);
                if (piece is null)
                    continue;
                if (piece.Color == by && (piece.Type == linePiece || piece.Type == queenType))
                    return true;
                break;
            }
        }

        return false;
    }

    private static bool TryTarget(Square from, int dFile, int dRank, out Square target)
    {
        target = default;
        var file = (int)from.File + dFile;
        var rank = from.Rank + dRank;
        if (file is < 1 or > 8 || rank is < 1 or > 8)
            return false;
        target = new Square((SquareFile)file, rank);
        return true;
    }
}