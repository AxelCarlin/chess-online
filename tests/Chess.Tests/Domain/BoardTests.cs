using Chess.Domain;

namespace Chess.Tests.Domain;

public class BoardTests
{
    [Fact]
    public void Inicial_Tiene_32_Piezas()
    {
        var pieces = Board.Initial().Pieces().ToList();
        Assert.Equal(32, pieces.Count);
        Assert.Equal(16, pieces.Count(p => p.Piece.Color == Color.White));
        Assert.Equal(16, pieces.Count(p => p.Piece.Color == Color.Black));
    }

    [Fact]
    public void Inicial_Coloca_Las_Piezas_En_Las_Casillas_Esperadas()
    {
        var board = Board.Initial();
        Assert.Equal(new Piece(PieceType.Rook, Color.White), board.Get(Square.Parse("a1")));
        Assert.Equal(new Piece(PieceType.Knight, Color.White), board.Get(Square.Parse("b1")));
        Assert.Equal(new Piece(PieceType.Bishop, Color.White), board.Get(Square.Parse("c1")));
        Assert.Equal(new Piece(PieceType.Queen, Color.White), board.Get(Square.Parse("d1")));
        Assert.Equal(new Piece(PieceType.King, Color.White), board.Get(Square.Parse("e1")));
        Assert.Equal(new Piece(PieceType.Pawn, Color.White), board.Get(Square.Parse("e2")));
        Assert.Equal(new Piece(PieceType.Rook, Color.Black), board.Get(Square.Parse("a8")));
        Assert.Equal(new Piece(PieceType.King, Color.Black), board.Get(Square.Parse("e8")));
        Assert.Equal(new Piece(PieceType.Pawn, Color.Black), board.Get(Square.Parse("a7")));
        Assert.Null(board.Get(Square.Parse("e4")));
    }

    [Fact]
    public void FindKing_Encuentra_Los_Reyes()
    {
        var board = Board.Initial();
        Assert.Equal(Square.Parse("e1"), board.FindKing(Color.White));
        Assert.Equal(Square.Parse("e8"), board.FindKing(Color.Black));
    }

    [Fact]
    public void Clone_Es_Independiente_De_La_Copia()
    {
        var original = Board.Initial();
        var clone = original.Clone();
        Assert.Equal(original.Pieces().ToList(), clone.Pieces().ToList());
        Assert.NotSame(original, clone);
    }
}