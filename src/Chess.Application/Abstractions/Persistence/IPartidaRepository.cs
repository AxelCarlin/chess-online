namespace Chess.Application.Abstractions.Persistence;

using Chess.Domain;

/// <summary>
/// Contrato de persistencia de partidas orientado a los casos de uso:
/// crear/iniciar, obtener estado, realizar movimiento, abandonar, finalizar
/// e historial del usuario. No expone operaciones CRUD genéricas.
/// </summary>
public interface IPartidaRepository
{
    Task<PartidaDatos?> ObtenerPorIdAsync(int idPartida, CancellationToken ct = default);

    /// <summary>
    /// Carga la partida **dentro de la transacción abierta** y bloquea la fila
    /// con <c>SELECT … FOR UPDATE</c> (igual que el cruce de matchmaking en
    /// Fase 10). Serializa las operaciones concurrentes sobre la partida: un
    /// segundo intento espera el bloqueo y, al despertar, observa el estado ya
    /// actualizado (turno, último FEN, finalización) antes de evaluarse.
    /// </summary>
    Task<PartidaDatos?> ObtenerPorIdConBloqueoAsync(int idPartida, CancellationToken ct = default);

    /// <summary>Crea la partida y devuelve el Id asignado.</summary>
    Task<int> AgregarAsync(PartidaDatos partida, CancellationToken ct = default);

    Task ActualizarAsync(PartidaDatos partida, CancellationToken ct = default);

    Task AgregarParticipanteAsync(ParticipantePartidaDatos participante, CancellationToken ct = default);

    /// <summary>Devuelve el color con que participa el usuario, o null si no participa.</summary>
    Task<ParticipantePartidaDatos?> ObtenerParticipanteAsync(int idPartida, int idUsuario, CancellationToken ct = default);

    /// <summary>Devuelve el participante del color indicado en la partida (para notificar al oponente).</summary>
    Task<ParticipantePartidaDatos?> ObtenerParticipantePorColorAsync(int idPartida, Color color, CancellationToken ct = default);

    /// <summary>Ids de partidas actualmente EnCurso (barrido del TimeoutWatchdog).</summary>
    Task<List<int>> ObtenerIdsEnCursoAsync(CancellationToken ct = default);

    /// <summary>Lee la configuración de partida por id (tiempos/modalidad del reloj) o null si no existe.</summary>
    Task<ConfiguracionPartidaDatos?> BuscarConfiguracionPartidaAsync(int idConfiguracionPartida, CancellationToken ct = default);

    /// <summary>Partidas en las que participó el usuario (historial).</summary>
    Task<List<ParticipacionPartidaDatos>> ObtenerParticipacionesPorUsuarioAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>Registra un evento de ciclo de vida de la partida (inicio, fin, desconexión...).</summary>
    Task AgregarEventoPartidaAsync(EventoPartidaDatos evento, CancellationToken ct = default);

    /// <summary>Obtiene los eventos registrados para una partida (auditoría / tests).</summary>
    Task<List<EventoPartidaDatos>> ObtenerEventosPartidaAsync(int idPartida, CancellationToken ct = default);

    /// <summary>Partidas terminadas en las que participó el usuario, paginadas.</summary>
    Task<(List<ParticipacionConConfiguracion> Items, int Total)> ObtenerParticipacionesTerminadasPaginadasAsync(
        int idUsuario,
        int page,
        int pageSize,
        CancellationToken ct = default);

}