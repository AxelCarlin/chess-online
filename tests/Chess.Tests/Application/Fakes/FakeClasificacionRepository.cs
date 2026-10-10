using Chess.Application.Abstractions.Persistence;
using Chess.Application.Clasificacion;
using Chess.Application.Contracts;

namespace Chess.Tests.Application.Fakes;

/// <summary>Fake en memoria de <see cref="IClasificacionRepository"/>.</summary>
public sealed class FakeClasificacionRepository : IClasificacionRepository
{
    public List<ClasificacionUsuarioDatos> Clasificaciones { get; } = [];

    /// <summary>Partidas ya liquidadas (idempotencia del fake).</summary>
    public HashSet<int> PartidasLiquidadas { get; } = [];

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
        => Task.FromResult(PartidasLiquidadas.Contains(idPartida));

    public Task<bool> ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoElo resultadoBlancas,
        int idSistemaClasificacion = 1,
        CancellationToken ct = default)
    {
        if (idUsuarioBlancas == idUsuarioNegras || PartidasLiquidadas.Contains(idPartida))
        {
            return Task.FromResult(false);
        }

        Asegurar(idUsuarioBlancas);
        Asegurar(idUsuarioNegras);

        var ratingBlancas = Clasificaciones.First(c => c.IdUsuario == idUsuarioBlancas).Puntuacion;
        var ratingNegras = Clasificaciones.First(c => c.IdUsuario == idUsuarioNegras).Puntuacion;

        var nuevoBlancas = CalculoElo.CalcularNuevoRating(ratingBlancas, ratingNegras, resultadoBlancas);
        var nuevoNegras = CalculoElo.CalcularNuevoRating(
            ratingNegras, ratingBlancas, CalculoElo.Invertir(resultadoBlancas));

        var indiceBlancas = Clasificaciones.FindIndex(c => c.IdUsuario == idUsuarioBlancas);
        var indiceNegras = Clasificaciones.FindIndex(c => c.IdUsuario == idUsuarioNegras);
        Clasificaciones[indiceBlancas] = Clasificaciones[indiceBlancas] with { Puntuacion = nuevoBlancas };
        Clasificaciones[indiceNegras] = Clasificaciones[indiceNegras] with { Puntuacion = nuevoNegras };

        PartidasLiquidadas.Add(idPartida);
        return Task.FromResult(true);
    }

    public FakeClasificacionRepository ConClasificacion(ClasificacionUsuarioDatos clasificacion)
    {
        Clasificaciones.Add(clasificacion);
        return this;
    }

    private void Asegurar(int idUsuario)
    {
        if (Clasificaciones.Any(c => c.IdUsuario == idUsuario))
        {
            return;
        }

        Clasificaciones.Add(new ClasificacionUsuarioDatos
        {
            IdUsuario = idUsuario,
            Puntuacion = CalculoElo.RatingInicial,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
        });
    }
}
