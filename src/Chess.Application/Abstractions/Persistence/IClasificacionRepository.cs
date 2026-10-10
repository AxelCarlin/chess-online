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
}
