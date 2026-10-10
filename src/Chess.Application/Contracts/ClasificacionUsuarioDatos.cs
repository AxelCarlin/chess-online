namespace Chess.Application.Contracts;

/// <summary>DTO de clasificación Elo de un usuario.</summary>
public sealed record ClasificacionUsuarioDatos
{
    /// <summary>Identificador del usuario (int, coherente con el esquema).</summary>
    public int IdUsuario { get; init; }

    /// <summary>Rating actual del jugador.</summary>
    public int Puntuacion { get; init; }

    /// <summary>Fecha de creación de la clasificación.</summary>
    public DateTime FechaCreacion { get; init; }

    /// <summary>Fecha de última modificación.</summary>
    public DateTime? FechaModificacion { get; init; }

    /// <summary>Estatus de la clasificación (1 = activo).</summary>
    public short Estatus { get; init; }
}
