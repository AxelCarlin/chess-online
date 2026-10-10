using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Tests.Application.Fakes;

/// <summary>Fake en memoria de <see cref="IEstadisticasRepository"/>.</summary>
public sealed class FakeEstadisticasRepository : IEstadisticasRepository
{
    public Dictionary<int, EstadisticasUsuarioDatos> Estadisticas { get; } = [];
    public Dictionary<int, List<LogroDatos>> Logros { get; } = [];

    public Task<EstadisticasUsuarioDatos?> ObtenerEstadisticasUsuarioAsync(
        int idUsuario,
        CancellationToken ct = default)
        => Task.FromResult(Estadisticas.TryGetValue(idUsuario, out var estadisticas) ? estadisticas : null);

    public Task<(List<RankingCategoriaDatos> Items, int Total)> ObtenerRankingCategoriaAsync(
        string tipo,
        int page,
        int pageSize,
        CancellationToken ct = default)
        => Task.FromResult<(List<RankingCategoriaDatos>, int)>((new List<RankingCategoriaDatos>(), 0));

    public Task<bool> VerificarLogroAsync(
        int idUsuario,
        string tipoLogro,
        CancellationToken ct = default)
        => Task.FromResult(false);

    public Task<List<LogroDatos>> ObtenerLogrosAsync(
        int idUsuario,
        CancellationToken ct = default)
        => Task.FromResult(Logros.TryGetValue(idUsuario, out var logros) ? logros : new List<LogroDatos>());

    public Task ActualizarRachaVictoriasAsync(
        int idUsuario,
        bool gano,
        CancellationToken ct = default)
        => Task.CompletedTask;

    public Task AplicarLogrosAsync(
        int idUsuario,
        CancellationToken ct = default)
        => Task.CompletedTask;

    public Task ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoPartida resultado,
        CancellationToken ct = default)
        => Task.CompletedTask;

    public FakeEstadisticasRepository ConEstadisticas(EstadisticasUsuarioDatos estadisticas)
    {
        Estadisticas[estadisticas.IdUsuario] = estadisticas;
        return this;
    }

    public FakeEstadisticasRepository ConLogros(int idUsuario, List<LogroDatos> logros)
    {
        Logros[idUsuario] = logros;
        return this;
    }
}