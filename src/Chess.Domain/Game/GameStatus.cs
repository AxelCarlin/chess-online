namespace Chess.Domain;

/// <summary>
/// Estado del motor de reglas. Solo describe lo que el tablero puede decidir
/// por sí mismo; abandono/tiempo agotado se adjudican fuera del motor.
/// </summary>
public enum GameStatus
{
    InProgress,
    Checkmate,
    Stalemate,
}

/// <summary>
/// Resultado conceptual de la partida (no ligado a IDs de persistencia).
/// "Victoria" y "Derrota" dependen del bando; el tablero sólo produce
/// jaque mate (gana un bando) y ahogado (tablas).
/// </summary>
public enum GameOutcome
{
    InProgress,
    WhiteWins,
    BlackWins,
    Draw,
}