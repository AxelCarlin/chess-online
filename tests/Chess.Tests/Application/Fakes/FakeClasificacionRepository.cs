using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Tests.Application.Fakes;

/// <summary>Fake en memoria de <see cref="IClasificacionRepository"/>.</summary>
public sealed class FakeClasificacionRepository : IClasificacionRepository
{
    public List<ClasificacionUsuarioDatos> Clasificaciones { get; } = [];

    public Task<ClasificacionUsuarioDatos?> ObtenerPorIdAsync(
        int idUsuario,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default)
        => Task.FromResult(Clasificaciones.FirstOrDefault(c => c.IdUsuario == idUsuario));

    public Task CrearAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default)
    {
        Clasificaciones.Add(entidad);
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default)
    {
        var indice = Clasificaciones.FindIndex(c => c.IdUsuario == entidad.IdUsuario);
        if (indice >= 0)
        {
            Clasificaciones[indice] = entidad;
        }

        return Task.CompletedTask;
    }

    public Task<(List<ClasificacionUsuarioDatos> Items, int Total)> ObtenerPaginadoAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var ordenadas = Clasificaciones
            .Where(c => c.Estatus == 1)
            .OrderByDescending(c => c.Puntuacion)
            .ThenBy(c => c.IdUsuario)
            .ToList();

        var items = ordenadas
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<(List<ClasificacionUsuarioDatos>, int)>((items, ordenadas.Count));
    }

    public Task<bool> ExisteHistorialParaPartidaAsync(
        int idPartida,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default)
        => Task.FromResult(false);

    public FakeClasificacionRepository ConClasificacion(ClasificacionUsuarioDatos clasificacion)
    {
        Clasificaciones.Add(clasificacion);
        return this;
    }
}
