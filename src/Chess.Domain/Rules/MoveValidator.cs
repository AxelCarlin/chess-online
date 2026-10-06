namespace Chess.Domain;

/// <summary>
/// Validación explícita de jugadas: devuelve un resultado con la razón de
/// cada rechazo en lugar de lanzar excepciones.
/// </summary>
internal static class MoveValidator
{
    public static MoveValidation Validate(Position position, Move move)
    {
        if (move.From == move.To)
            return MoveValidation.Invalid("El destino de la jugada es igual al origen.");

        var pieceOnSquare = position.Board.Get(move.From);
        if (pieceOnSquare is null)
            return MoveValidation.Invalid($"No hay ninguna pieza en {move.From.Name}.");

        if (move.Piece != pieceOnSquare)
            return MoveValidation.Invalid("La pieza indicada no coincide con la pieza de la casilla de origen.");

        if (pieceOnSquare.Color != position.ToMove)
            return MoveValidation.Invalid($"No es el turno de las {(pieceOnSquare.Color == Color.White ? "blancas" : "negras")}.");

        if (move.Promotion is { } promotion
            && promotion is not (PieceType.Queen or PieceType.Rook or PieceType.Bishop or PieceType.Knight))
            return MoveValidation.Invalid("La promoción sólo puede ser a Dama, Torre, Alfil o Caballo (nunca a Rey ni a Peón).");

        if (move.Promotion is not null && !IsPromotionRank(position.ToMove, move.To))
            return MoveValidation.Invalid("La promoción sólo puede realizarse en la última fila.");

        var pseudoFromSquare = MoveGenerator.GeneratePseudoLegalMoves(position)
            .Where(m => m.From == move.From)
            .ToList();
        var hasPseudo = pseudoFromSquare.Any(m => MovesMatch(m, move));

        if (!hasPseudo)
        {
            if (pieceOnSquare.Type == PieceType.King && move.Castling is { } side)
                return CastleReason(position, pieceOnSquare.Color, side);
            if (pieceOnSquare.Type == PieceType.Pawn && move.IsEnPassant)
                return MoveValidation.Invalid("La captura al paso no está disponible en esta posición.");
            return MoveValidation.Invalid(
                $"Las {(pieceOnSquare.Color == Color.White ? "blancas" : "negras")} no pueden mover de {move.From.Name} a {move.To.Name} conforme a las reglas de la pieza.");
        }

        if (MoveGenerator.GenerateLegalMoves(position).Any(m => MovesMatch(m, move)))
            return MoveValidation.Ok;

        return MoveValidation.Invalid("La jugada deja el propio rey en jaque.");
    }

    private static bool IsPromotionRank(Color color, Square to) =>
        color == Color.White ? to.Rank == 8 : to.Rank == 1;

    private static bool MovesMatch(Move left, Move right) =>
        left.From == right.From
        && left.To == right.To
        && left.Promotion == right.Promotion
        && left.Castling == right.Castling
        && left.IsEnPassant == right.IsEnPassant;

    private static MoveValidation CastleReason(Position position, Color color, CastlingSide side)
    {
        var rank = color == Color.White ? 1 : 8;
        var rookSquare = new Square(side == CastlingSide.KingSide ? SquareFile.H : SquareFile.A, rank);

        if (!position.CastlingRights.Has(color, side))
            return MoveValidation.Invalid("El enroque no está disponible: el rey o la torre ya se han movido.");

        if (position.Board.Get(rookSquare) is not { Type: PieceType.Rook, Color: var rookColor } || rookColor != color)
            return MoveValidation.Invalid("No hay una torre propia en la esquina para enrocar.");

        var between = side == CastlingSide.KingSide
            ? new[] { new Square(SquareFile.F, rank), new Square(SquareFile.G, rank) }
            : new[] { new Square(SquareFile.B, rank), new Square(SquareFile.C, rank), new Square(SquareFile.D, rank) };
        if (between.Any(s => position.Board.Get(s) is not null))
            return MoveValidation.Invalid("Hay piezas entre el rey y la torre.");

        if (MoveGenerator.IsInCheck(position, color))
            return MoveValidation.Invalid("El rey no puede enrocar mientras está en jaque.");

        var traversed = side == CastlingSide.KingSide
            ? new[] { new Square(SquareFile.F, rank), new Square(SquareFile.G, rank) }
            : new[] { new Square(SquareFile.C, rank), new Square(SquareFile.D, rank) };
        var opponent = color.Opponent();
        if (traversed.Any(s => MoveGenerator.IsSquareAttacked(position.Board, s, opponent)))
            return MoveValidation.Invalid("El rey atravesaría una casilla atacada durante el enroque.");

        return MoveValidation.Invalid("El enroque no es posible en esta posición.");
    }
}