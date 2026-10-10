namespace Chess.Application.Contracts;

/// <summary>DTO para información de logro.</summary>
public sealed record LogroDatos
{
    /// <summary>Id del logro (coincide con <c>Logro.Id</c> sembrado).</summary>
    public int Id { get; init; }

    /// <summary>Tipo o nombre del logro.</summary>
    public string Tipo { get; init; } = string.Empty;

    /// <summary>Descripción del logro.</summary>
    public string? Descripcion { get; init; }

    /// <summary>Meta a alcanzar para desbloquear el logro.</summary>
    public int Meta { get; init; }

    /// <summary>Progreso actual del usuario hacia la meta.</summary>
    public int Progreso { get; init; }

    /// <summary>Indica si el usuario ya desbloqueó el logro.</summary>
    public bool Desbloqueado { get; init; }

    /// <summary>Fecha en que fue desbloqueado.</summary>
    public DateTime? FechaDesbloqueo { get; init; }

    /// <summary>Indica si el logro está activo/reciente.</summary>
    public bool EstaActivo { get; init; }
}
