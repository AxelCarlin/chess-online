namespace Chess.Application.Catalogos;

/// <summary>
/// Catálogos conceptuales de la aplicación. Los valores numéricos coinciden
/// con los catálogos sembrados en PostgreSQL (database/seed/seed.sql);
/// Infrastructure realizará el mapeo final a las tablas catalogos cuando
/// implemente la persistencia.
/// </summary>
public enum EstadoPartida
{
    Pendiente = 1,
    EnCurso = 2,
    Finalizada = 3,
}

public enum ResultadoPartida
{
    VictoriaBlancas = 1,
    VictoriaNegras = 2,
    Tablas = 3,
}

public enum MotivoFinalizacionPartida
{
    JaqueMate = 1,
    Abandono = 2,
    TiempoAgotado = 3,
    Tablas = 4,
}

public enum EstadoSolicitudEmparejamiento
{
    Pendiente = 1,
    Emparejada = 2,
    Cancelada = 3,
}

/// <summary>Eventos del control de tiempo (IDs coherentes con seed.sql, tabla TipoEventoReloj).</summary>
public enum TipoEventoReloj
{
    Iniciado = 1,
    Pausado = 2,
    TiempoAgotado = 3,
}

/// <summary>Eventos de ciclo de vida de la partida (IDs coherentes con seed.sql, tabla TipoEventoPartida).</summary>
public enum TipoEventoPartida
{
    PartidaIniciada = 1,
    MovimientoRealizado = 2,
    PartidaFinalizada = 3,
    JugadorDesconectado = 4,
}

public enum TipoMovimiento
{
    Normal = 1,
    Captura = 2,
    Enroque = 3,
    CapturaAlPaso = 4,
    Promocion = 5,
}

/// <summary>Tipos de racha (IDs coherentes con seed.sql, tabla TipoRacha).</summary>
public enum TipoRacha
{
    /// <summary>Victorias consecutivas: una derrota o unas tablas la reinician.</summary>
    VictoriasConsecutivas = 1,
}

/// <summary>
/// Tipos de logro (IDs coherentes con seed.sql, tabla TipoLogro). Determinan
/// contra qué progreso se evalúa la <c>Meta</c> de cada <c>Logro</c>.
/// </summary>
public enum TipoLogro
{
    /// <summary>Progreso = partidas jugadas (<c>EstadisticaJugador.PartidasJugadas</c>).</summary>
    PartidasJugadas = 1,

    /// <summary>Progreso = partidas ganadas (<c>EstadisticaJugador.PartidasGanadas</c>).</summary>
    Victorias = 2,

    /// <summary>Progreso = mejor racha de victorias (<c>RachaUsuario.ValorMaximo</c>).</summary>
    RachaVictorias = 3,
}

/// <summary>Parámetros fijos de la aplicación (decisión Fase 2: el registro de
/// usuarios reales firma con el usuario sistema).</summary>
public static class ParametrosAplicacion
{
    public const int IdUsuarioSistema = 1;
    public const int IdEstadoUsuarioActivo = 1;
}