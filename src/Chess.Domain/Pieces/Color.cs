namespace Chess.Domain;

/// <summary>Color de un bando. El blanco mueve primero.</summary>
public enum Color
{
    White,
    Black,
}

public static class ColorExtensions
{
    public static Color Opponent(this Color color) =>
        color == Color.White ? Color.Black : Color.White;
}