using Chess.Domain;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Traducciones deterministas entre los valores del dominio (y de los catálogos
/// conceptuales de Application) y los id de las tablas catálogo sembradas en
/// PostgreSQL (database/seed/seed.sql). Los ids de los catálogos son fijos por
/// diseño de Fase 5; aquí se materializa esa equivalencia sin consultas
/// adicionales. La tabla Casilla se siembra en orden file-major: a1=1..h1=8,
/// a2=9..h8=64 (sección 11 del seed).
/// </summary>
internal static class Mapeos
{
    // ColorPieza (seed): Blanco=1, Negro=2.
    public static int ColorAId(Color color) => (int)color + 1;

    public static Color IdAColor(int id) => id switch
    {
        1 => Color.White,
        2 => Color.Black,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Id de ColorPieza no reconocido."),
    };

    // TipoPieza (seed): Peón=1, Caballo=2, Alfil=3, Torre=4, Dama=5, Rey=6.
    // El orden del enum de dominio (PieceType) no coincide con los ids.
    public static int PiezaAId(PieceType pieza) => pieza switch
    {
        PieceType.Pawn => 1,
        PieceType.Knight => 2,
        PieceType.Bishop => 3,
        PieceType.Rook => 4,
        PieceType.Queen => 5,
        PieceType.King => 6,
        _ => throw new ArgumentOutOfRangeException(nameof(pieza), pieza, "Tipo de pieza no reconocido."),
    };

    public static PieceType? IdAPieza(int? id) => id switch
    {
        null => null,
        1 => PieceType.Pawn,
        2 => PieceType.Knight,
        3 => PieceType.Bishop,
        4 => PieceType.Rook,
        5 => PieceType.Queen,
        6 => PieceType.King,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Id de TipoPieza no reconocido."),
    };

    // Casilla (seed): orden file-major por fila → id = (fila - 1) * 8 + columna,
    // con columna a=1..h=8. Verificado contra la tabla sembrada en la BD.
    public static int CasillaAId(string nombre)
    {
        if (!Square.TryParse(nombre, out var casilla))
        {
            throw new ArgumentException($"Casilla mal formada: '{nombre}' (esperado a1..h8).", nameof(nombre));
        }

        return (casilla.Rank - 1) * 8 + (int)casilla.File;
    }

    public static string IdACasilla(int id)
    {
        if (id is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Id de Casilla fuera de 1..64.");
        }

        var fila = (id - 1) / 8 + 1;
        var columna = (id - 1) % 8 + 1;
        return $"{(char)('a' + columna - 1)}{fila}";
    }
}