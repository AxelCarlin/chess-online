using Chess.Domain;

namespace Chess.Tests.Domain;

public class SquareTests
{
    [Theory]
    [InlineData("a1", SquareFile.A, 1)]
    [InlineData("h8", SquareFile.H, 8)]
    [InlineData("e4", SquareFile.E, 4)]
    [InlineData("d5", SquareFile.D, 5)]
    public void Parse_Construye_La_Casilla_Correcta(string name, SquareFile file, int rank)
    {
        var square = Square.Parse(name);
        Assert.Equal(file, square.File);
        Assert.Equal(rank, square.Rank);
        Assert.Equal(name, square.Name);
    }

    [Theory]
    [InlineData("a0")]
    [InlineData("i1")]
    [InlineData("z9")]
    [InlineData("e")]
    [InlineData("e42")]
    [InlineData("")]
    [InlineData("1e")]
    public void Parse_Rechaza_Casillas_Invalidas(string name)
    {
        Assert.False(Square.TryParse(name, out _));
        Assert.Throws<FormatException>(() => Square.Parse(name));
    }

    [Fact]
    public void Constructor_Rechaza_Fila_Fuera_Del_Tablero()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new Square(SquareFile.A, 0));

    [Fact]
    public void Constructor_Rechaza_Archivo_Fuera_Del_Rango()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new Square((SquareFile)9, 4));

    [Fact]
    public void FenIndex_Corners_En_Orden_FEN()
    {
        Assert.Equal(0, Square.Parse("a8").FenIndex);
        Assert.Equal(7, Square.Parse("h8").FenIndex);
        Assert.Equal(56, Square.Parse("a1").FenIndex);
        Assert.Equal(63, Square.Parse("h1").FenIndex);
        Assert.Equal(36, Square.Parse("e4").FenIndex);
    }

    [Fact]
    public void At_Reconstruye_La_Casilla_Desde_El_Indice()
    {
        for (var i = 0; i < 64; i++)
            Assert.Equal(i, Square.At(i).FenIndex);
    }

    [Fact]
    public void All_Contiene_64_Casillas_Unicas_En_Orden_Determinista()
    {
        Assert.Equal(64, Square.All.Count);
        Assert.Equal(Square.Parse("a8"), Square.All[0]);
        Assert.Equal(Square.Parse("h1"), Square.All[63]);
        Assert.Equal(64, Square.All.Distinct().Count());
    }
}