using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.Clasificacion;
using Chess.Application.Contracts;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Persistencia de la clasificación Elo de los usuarios sobre el esquema
/// existente (<c>ClasificacionUsuario</c> / <c>HistorialClasificacion</c>).
/// La capa Application no referencia tipos de Infrastructure: los datos cruzan
/// como DTOs (<see cref="ClasificacionUsuarioDatos"/>).
/// </summary>
public interface IClasificacionRepository
{
    /// <summary>
    /// Clasificación activa del usuario para un sistema de clasificación, o
    /// <c>null</c> si aún no tiene una fila.
    /// </summary>
    Task<ClasificacionUsuarioDatos?> ObtenerPorIdAsync(
        int idUsuario,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default);

    /// <summary>Crea la fila de clasificación inicial del usuario.</summary>
    Task CrearAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default);

    /// <summary>Actualiza la puntuación de la clasificación existente del usuario.</summary>
    Task ActualizarAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default);

    /// <summary>
    /// Clasificaciones activas ordenadas por puntuación descendente, paginadas.
    /// <paramref name="page"/> es 1-based; <paramref name="pageSize"/> se acota a
    /// 100 como máximo.
    /// </summary>
    Task<(List<ClasificacionUsuarioDatos> Items, int Total)> ObtenerPaginadoAsync(
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>
    /// Indica si la partida ya tiene un registro en <c>HistorialClasificacion</c>
    /// (control de idempotencia de la liquidación Elo).
    /// </summary>
    Task<bool> ExisteHistorialParaPartidaAsync(
        int idPartida,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default);

    /// <summary>
    /// Liquida la clasificación Elo de una partida ya finalizada, de forma
    /// <b>idempotente</b> y bajo <b>bloqueo pesimista</b> de ambas filas
    /// (<c>SELECT … FOR UPDATE</c>, orden por <c>IdUsuario</c>). Da de alta la
    /// clasificación con rating inicial si el jugador no tenía una, calcula los
    /// nuevos ratings con <see cref="CalculoElo"/> y escribe las dos filas de
    /// <c>HistorialClasificacion</c>.
    /// </summary>
    /// <returns>
    /// <c>true</c> si la liquidación se aplicó en esta llamada; <c>false</c>
    /// cuando ya estaba liquidada (no-op idempotente) o la partida no es válida.
    /// El retorno permite a <see cref="LiquidarPartidaFin"/> ejecutar solo una
    /// vez las proyecciones derivadas (estadísticas, rachas, logros).
    /// </returns>
    /// <remarks>
    /// Debe invocarse dentro de una transacción abierta (el bloqueo solo es
    /// efectivo mientras la transacción está viva; ver
    /// <see cref="LiquidarPartidaFin"/>).
    /// </remarks>
    Task<bool> ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoElo resultadoBlancas,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default);
}
