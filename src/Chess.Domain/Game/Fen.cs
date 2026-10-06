using System.Text;

namespace Chess.Domain;

/// <summary>
/// Conversión FEN ↔ Position.
/// Fase 6: se implementa generación completa y lectura (parser) mínima.
/// La generación sirve para persistir la posición tras cada jugada
/// (columna Movimiento.FEN); el parser permite reconstruir posiciones
/// (replay y pruebas).
/// </summary>
public static class Fen
{
    public const string Initial =
        "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static Position Parse(string fen)
    {
        if (string.IsNullOrWhiteSpace(fen))
            throw new ArgumentException("FEN vacío.", nameof(fen));

        var parts = fen.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            throw new FormatException("FEN debe contener al menos: colocación, turno, enroque y al paso.");

        var board = Board.Empty();
        var file = 0;
        var rank = 8;

        foreach (var ch in parts[0])
        {
            if (ch == '/')
            {
                if (file != 8)
                    throw new FormatException("Fila FEN con longitud incorrecta.");
                file = 0;
                rank--;
                if (rank < 1)
                    throw new FormatException("Demasiadas filas en la colocación FEN.");
            }
            else if (char.IsDigit(ch))
            {
                file += ch - '0';
            }
            else
            {
                var type = char.ToLowerInvariant(ch) switch
                {
                    'k' => PieceType.King,
                    'q' => PieceType.Queen,
                    'r' => PieceType.Rook,
                    'b' => PieceType.Bishop,
                    'n' => PieceType.Knight,
                    'p' => PieceType.Pawn,
                    _ => throw new FormatException($"Carácter de pieza desconocido: '{ch}'."),
                };
                var color = char.IsUpper(ch) ? Color.White : Color.Black;
                if (file is < 0 or > 7 || rank is < 1 or > 8)
                    throw new FormatException("Colocación FEN fuera del tablero.");
                board.Place(new Square((SquareFile)(file + 1), rank), new Piece(type, color));
                file++;
            }
        }

        if (rank != 1 || file != 8)
            throw new FormatException("La colocación FEN no describe un tablero completo.");

        var toMove = parts[1] switch
        {
            "w" => Color.White,
            "b" => Color.Black,
            _ => throw new FormatException($"Turno FEN desconocido: '{parts[1]}'."),
        };

        var castling = CastlingRights.None;
        if (parts[2] != "-")
        {
            foreach (var ch in parts[2])
            {
                castling |= ch switch
                {
                    'K' => CastlingRights.WhiteKingSide,
                    'Q' => CastlingRights.WhiteQueenSide,
                    'k' => CastlingRights.BlackKingSide,
                    'q' => CastlingRights.BlackQueenSide,
                    _ => throw new FormatException($"Derecho de enroque desconocido: '{ch}'."),
                };
            }
        }

        Square? enPassant = null;
        if (parts[3] != "-")
        {
            if (!Square.TryParse(parts[3], out var ep))
                throw new FormatException($"Destino de captura al paso inválido: '{parts[3]}'.");
            enPassant = ep;
        }

        var halfmove = parts.Length > 4 && int.TryParse(parts[4], out var hm) ? hm : 0;
        var fullmove = parts.Length > 5 && int.TryParse(parts[5], out var fm) ? fm : 1;

        return new Position(board, toMove, castling, enPassant, halfmove, fullmove);
    }

    public static string ToFen(Position position)
    {
        var sb = new StringBuilder();

        for (var rank = 8; rank >= 1; rank--)
        {
            var empty = 0;
            for (var fileIndex = 1; fileIndex <= 8; fileIndex++)
            {
                var piece = position.Board.Get(new Square((SquareFile)fileIndex, rank));
                if (piece is null)
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                {
                    sb.Append(empty);
                    empty = 0;
                }

                var letter = Letter(piece.Type);
                sb.Append(piece.Color == Color.White ? char.ToUpperInvariant(letter) : char.ToLowerInvariant(letter));
            }

            if (empty > 0)
                sb.Append(empty);
            if (rank > 1)
                sb.Append('/');
        }

        sb.Append(' ').Append(position.ToMove == Color.White ? 'w' : 'b');
        sb.Append(' ').Append(position.CastlingRights.ToFen());
        sb.Append(' ').Append(position.EnPassantTarget?.Name ?? "-");
        sb.Append(' ').Append(position.HalfmoveClock);
        sb.Append(' ').Append(position.FullmoveNumber);
        return sb.ToString();
    }

    internal static char Letter(PieceType type) => type switch
    {
        PieceType.King => 'k',
        PieceType.Queen => 'q',
        PieceType.Rook => 'r',
        PieceType.Bishop => 'b',
        PieceType.Knight => 'n',
        PieceType.Pawn => 'p',
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}