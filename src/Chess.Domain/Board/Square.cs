namespace Chess.Domain;

/// <summary>Columna (archivo) del tablero de ajedrez, a..h.</summary>
public enum SquareFile : byte
{
    A = 1,
    B = 2,
    C = 3,
    D = 4,
    E = 5,
    F = 6,
    G = 7,
    H = 8,
}

/// <summary>
/// Casilla del tablero: archivo (a..h) y fila (1..8).
/// Value object inmutable: una casilla fuera del tablero no puede
/// representarse (el constructor rechaza filas fuera de 1..8).
/// </summary>
public readonly struct Square : IEquatable<Square>
{
    public SquareFile File { get; }

    public int Rank { get; }

    public Square(SquareFile file, int rank)
    {
        if ((byte)file is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(file), file, "El archivo de una casilla debe estar entre a y h.");
        if (rank is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "La fila de una casilla debe estar entre 1 y 8.");
        File = file;
        Rank = rank;
    }

    /// <summary>Nombre algebraico corto, p. ej. "e4".</summary>
    public string Name => $"{(char)('a' + (int)File - 1)}{Rank}";

    /// <summary>Índice 0..63 en orden de lectura FEN (0 = a8, 63 = h1).</summary>
    public int FenIndex => (8 - Rank) * 8 + (int)File - 1;

    public static Square Parse(string name)
        => TryParse(name, out var square)
            ? square
            : throw new FormatException($"'{name}' no es una casilla válida (formato esperado: a1..h8).");

    public static bool TryParse(string? name, out Square square)
    {
        square = default;
        if (string.IsNullOrEmpty(name) || name.Length != 2)
            return false;
        var file = name[0] - 'a' + 1;
        var rank = name[1] - '0';
        if (file is < 1 or > 8 || rank is < 1 or > 8)
            return false;
        square = new Square((SquareFile)file, rank);
        return true;
    }

    /// <summary>
    /// Todas las casillas en orden FEN (a8, b8, …, h8, a7, …, h1).
    /// Orden fijo y determinista, base de la generación de jugadas.
    /// </summary>
    public static IReadOnlyList<Square> All { get; } = BuildAll();

    /// <summary>Casilla desde índice FEN (0..63).</summary>
    public static Square At(int fenIndex)
    {
        if (fenIndex is < 0 or > 63)
            throw new ArgumentOutOfRangeException(nameof(fenIndex));
        var file = (fenIndex & 7) + 1;
        var rank = 8 - (fenIndex >> 3);
        return new Square((SquareFile)file, rank);
    }

    private static Square[] BuildAll()
    {
        var squares = new Square[64];
        for (var i = 0; i < 64; i++)
            squares[i] = At(i);
        return squares;
    }

    public bool Equals(Square other) => File == other.File && Rank == other.Rank;

    public override bool Equals(object? obj) => obj is Square other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(File, Rank);

    public static bool operator ==(Square left, Square right) => left.Equals(right);

    public static bool operator !=(Square left, Square right) => !left.Equals(right);

    public override string ToString() => Name;
}