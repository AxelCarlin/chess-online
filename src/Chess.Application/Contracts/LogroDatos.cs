namespace Chess.Application.Contracts;

/// <summary>DTO para información de logro.</summary>
public sealed record LogroDatos
{
    /// <summary>Tipo o nombre del logro.</summary>
    public string Tipo { get; init; } = string.Empty;

    /// <summary>Descripción del logro.</summary>
    public string? Descripcion { get; init; }

    /// <summary>Fecha en que fue desbloqueado.</summary>
    public DateTime? FechaDesbloqueo { get; init; }

    /// <summary>Indica si el logro está activo/reciente.</summary>
    public bool EstaActivo { get; init; }
}
