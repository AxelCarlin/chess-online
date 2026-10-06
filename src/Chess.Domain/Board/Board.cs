namespace Chess.Domain;

/// <summary>
/// Tablero de 8×8 representado como arreglo de 64 casillas en orden FEN
/// (0 = a8 … 63 = h1). Superficie de lectura pública; la mutación está
/// restringida al motor de reglas y al parser FEN (misma asamblea).
/// </summary>
public sealed class Board
{
    private readonly Piece?[] _squares = new Piece?[64];

    private Board()
    {
    }

    public Piece? Get(Square square) => _squares[square.FenIndex];

    public Piece? this[Square square] => Get(square);

    /// <summary>Coloca (o retira) una pieza. Uso interno del motor/parser.</summary>
    internal void Place(Square square, Piece? piece) => _squares[square.FenIndex] = piece;

    public Board Clone()
    {
        var copy = new Board();
        Array.Copy(_squares, copy._squares, 64);
        return copy;
    }

    public Square FindKing(Color color)
    {
        foreach (var square in Square.All)
        {
            if (_squares[square.FenIndex] is { Type: PieceType.King, Color: var pieceColor } && pieceColor == color)
                return square;
        }

        throw new InvalidOperationException($"No hay rey de color {color} en el tablero.");
    }

    /// <summary>Enumera las piezas con su casilla (útil para pruebas y UI).</summary>
    public IEnumerable<(Square Square, Piece Piece)> Pieces()
    {
        for (var i = 0; i < 64; i++)
        {
            if (_squares[i] is { } piece)
                yield return (Square.At(i), piece);
        }
    }

    public static Board Empty() => new();

    /// <summary>Posición inicial estándar del ajedrez.</summary>
    public static Board Initial()
    {
        var board = new Board();
        var backRank = new[]
        {
            PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen,
            PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook,
        };
        for (var fileIndex = 1; fileIndex <= 8; fileIndex++)
        {
            var file = (SquareFile)fileIndex;
            board.Place(new Square(file, 1), new Piece(backRank[fileIndex - 1], Color.White));
            board.Place(new Square(file, 2), new Piece(PieceType.Pawn, Color.White));
            board.Place(new Square(file, 7), new Piece(PieceType.Pawn, Color.Black));
            board.Place(new Square(file, 8), new Piece(backRank[fileIndex - 1], Color.Black));
        }

        return board;
    }
}