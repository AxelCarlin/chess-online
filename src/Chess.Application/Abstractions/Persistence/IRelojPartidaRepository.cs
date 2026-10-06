namespace Chess.Application.Abstractions.Persistence;

/// <summary>Fila de RelojPartida expresada para los casos de uso (frontera de persistencia).</summary>
public sealed record RelojPartidaDatos(
    int IdRelojPartida,
    int IdPartida,
    int TiempoInicial,
    int Incremento,
    int TiempoBlanco,
    int TiempoNegro);

/// <summary>Datos para crear la fila de reloj al iniciar la partida.</summary>
public sealed record RelojPartidaInicial(
    int IdPartida,
    int TiempoInicial,
    int Incremento,
    int IdUsuarioCrea);

/// <summary>Evento de reloj ya persistido.</summary>
public sealed record EventoRelojDatos(
    int Id,
    int IdRelojPartida,
    int IdUsuario,
    int IdTipoEventoReloj,
    int TiempoRestante,
    DateTime FechaEvento);

/// <summary>Evento de reloj a persistir.</summary>
public sealed record EventoRelojNuevo(
    int IdUsuario,
    int IdTipoEventoReloj,
    int TiempoRestante,
    DateTime FechaEvento);

/// <summary>
/// Persistencia de relojes y eventos de reloj. No hay borrado físico; los
/// tiempos restantes conocidos se guardan en la fila de <c>RelojPartida</c> y
/// los actos (inicio/pausa/agotado) se narran con <c>EventoReloj</c>. La
/// unidad de TiempoInicial/Incremento/TiempoBlanco/TiempoNegro es
/// <b>segundos</b> (perfil de referencia del seed: 600 ≈ 10 min).
/// </summary>
public interface IRelojPartidaRepository
{
    /// <summary>Crea la fila del reloj (TiempoBlanco=TiempoNegro=TiempoInicial).</summary>
    Task<int> AgregarAsync(RelojPartidaInicial reloj, CancellationToken ct = default);

    /// <summary>Carga la fila del reloj por id de partida, o null si no existe (partida sin reloj).</summary>
    Task<RelojPartidaDatos?> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default);

    /// <summary>Actualiza los tiempos restantes registrados del reloj.</summary>
    Task ActualizarTiemposAsync(int idRelojPartida, int tiempoBlanco, int tiempoNegro, CancellationToken ct = default);

    /// <summary>Agrega un evento al historial del reloj.</summary>
    Task<int> AgregarEventoAsync(int idRelojPartida, EventoRelojNuevo evento, CancellationToken ct = default);

    /// <summary>Último evento narrado (mayor FechaEvento; empate → mayor Id).</summary>
    Task<EventoRelojDatos?> ObtenerUltimoEventoAsync(int idRelojPartida, CancellationToken ct = default);
}
