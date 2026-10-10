namespace Chess.Application.Contracts;

/// <summary>DTO para el ranking por categoría.</summary>
public sealed record RankingCategoriaDatos
{
    /// <summary>Posición en el ranking.</summary>
    public int Posicion { get; init; }

    /// <summary>Identificador del usuario (int, coherente con el esquema).</summary>
    public int IdUsuario { get; init; }

    /// <summary>Rating/puntuación actual.</summary>
    public int Puntuacion { get; init; }

    /// <summary>Nombre del usuario, si está disponible.</summary>
    public string? NombreUsuario { get; init; }
}
