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
}

/// <summary>Error de aplicación: código + mensaje legible.</summary>
public readonly record struct ApplicationError(ErrorCode Code, string Message)
{
    public static ApplicationError New(ErrorCode code, string message) => new(code, message);
}