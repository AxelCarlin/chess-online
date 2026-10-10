namespace Chess.Application.Contracts;

/// <summary>DTO para historial de partidas.</summary>
public sealed record HistorialPartidaDatos
{
    /// <summary>Identificador de la partida.</summary>
    public int Id { get; init; }

    /// <summary>Fecha y hora de la partida.</summary>
    public DateTime Fecha { get; init; }

    /// <summary>Tipo de modalidad (ajedrez_rápido, ajedrez_estándar, etc.).</summary>
    public string? Tipo { get; init; }

    /// <summary>Resultado de la partida.</summary>
    public string? Resultado { get; init; }

    /// <summary>Nombre o identificador del oponente.</summary>
    public string? Oponente { get; init; }

    /// <summary>Duración de la partida en TimeSpan.</summary>
    public TimeSpan Duracion { get; init; }
}
