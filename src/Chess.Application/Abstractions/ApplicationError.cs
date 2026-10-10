namespace Chess.Application.Abstractions;

/// <summary>
/// Códigos de error de aplicación. La capa API los convertirá después a
/// HTTP/SignalR; aquí representan situaciones de negocio, no respuestas HTTP.
/// </summary>
public enum ErrorCode
{
    /// <summary>Operación no permitida en el estado actual (fallback genérico).</summary>
    OperacionInvalida,

    /// <summary>Casilla en formato incorrecto (no es a1..h8).</summary>
    CasillaInvalida,

    // ── Usuario ────────────────────────────────────────────────────────────
    UsuarioInexistente,
    CorreoOcupado,
    CredencialesInvalidas,

    /// <summary>La contraseña actual no coincide con la almacenada (cambio de contraseña, Ronda U).</summary>
    ContrasenaActualIncorrecta,

    // ── Emparejamiento ─────────────────────────────────────────────────────
    EmparejamientoNoEncontrado,
    SolicitudDuplicada,
    SolicitudYaAtendida,

    // ── Partida ────────────────────────────────────────────────────────────
    PartidaNoEncontrada,
    PartidaTerminada,
    PartidaNoEnCurso,
    UsuarioNoParticipante,
    MovimientoIlegal,
    TurnoIncorrecto,

    // ── Replay ─────────────────────────────────────────────────────────────
    MovimientoNoEncontrado,

    // ── Identidad y matchmaking (Fase 10) ─────────────────────────────────
    /// <summary>La petición no tiene un usuario autenticado.</summary>
    UsuarioNoAutenticado,

    /// <summary>El usuario autenticado no está activo (no puede usar el servicio).</summary>
    UsuarioInactivo,

    /// <summary>Los parámetros de partida solicitados no existen en los catálogos.</summary>
    ParametrosPartidaInvalidos,

    // ── Etapa online (Fase 12) ───────────────────────────────────────────
    /// <summary>Conflicto detectado al persistir por concurrencia (p. ej. violación del índice (IdPartida, Numero)).</summary>
    ConflictoConcurrencia,

    /// <summary>Petición de movimiento mal formada (origen/destino/promoción no cogniibles).</summary>
    MovimientoMalFormado,

    // ── Clasificación y estadísticas (Fase 16-17) ──────────────────────────
    /// <summary>El usuario no tiene clasificación registrada en el sistema indicado.</summary>
    ClasificacionNoEncontrada,

    /// <summary>El usuario no tiene estadísticas registradas.</summary>
    EstadisticasNoEncontradas,

    // ── Logros (Fase 18) ───────────────────────────────────────────────────
    /// <summary>El logro ya había sido desbloqueado por el usuario.</summary>
    LogroDuplicado,
}

/// <summary>Error de aplicación: código + mensaje legible.</summary>
public readonly record struct ApplicationError(ErrorCode Code, string Message)
{
    public static ApplicationError New(ErrorCode code, string message) => new(code, message);
}