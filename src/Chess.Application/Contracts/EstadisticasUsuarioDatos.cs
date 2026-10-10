namespace Chess.Application.Contracts;

/// <summary>DTO de estadísticas completas para un usuario.</summary>
public sealed record EstadisticasUsuarioDatos
{
    /// <summary>Identificador del usuario (int, coherente con el esquema).</summary>
    public int IdUsuario { get; init; }

    /// <summary>Total de partidas jugadas.</summary>
    public int TotalPartidas { get; init; }

    /// <summary>Número de partidas ganadas.</summary>
    public int PartidasGanadas { get; init; }

    /// <summary>Número de partidas empatadas.</summary>
    public int PartidasEmpatadas { get; init; }

    /// <summary>Número de partidas perdidas.</summary>
    public int PartidasPerdidas { get; init; }

    /// <summary>Puntuación total acumulada.</summary>
    public int PuntuacionTotal { get; init; }

    /// <summary>Fecha de la última partida jugada.</summary>
    public DateTime? UltimaPartida { get; init; }

    /// <summary>Mejor racha actual de victorias.</summary>
    public int MejorRachaActual { get; init; }

    /// <summary>Mejor racha histórica de victorias.</summary>
    public int MejorRachaHistorial { get; init; }

    /// <summary>Lista de logros del usuario.</summary>
    public List<LogroDatos> Logros { get; init; } = [];
}
