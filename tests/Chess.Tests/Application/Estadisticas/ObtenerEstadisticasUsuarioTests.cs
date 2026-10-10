using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Estadisticas;
using Chess.Application.Contracts;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Estadisticas;

/// <summary>
/// Autorización de las estadísticas (Fase 17, T17.5/D2): el caso de uso lee la
/// identidad del token y solo devuelve las estadísticas del propio usuario.
/// </summary>
public class ObtenerEstadisticasUsuarioTests
{
    [Fact]
    public async Task Sin_usuario_autenticado_devuelve_no_autenticado()
    {
        var repo = new FakeEstadisticasRepository().ConEstadisticas(Estadisticas(7));
        var caso = new ObtenerEstadisticasUsuario(repo, new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Devuelve_las_estadisticas_del_usuario_autenticado()
    {
        var repo = new FakeEstadisticasRepository().ConEstadisticas(Estadisticas(7));
        var caso = new ObtenerEstadisticasUsuario(repo, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        Assert.Equal(7, resultado.Value!.IdUsuario);
        Assert.Equal(3, resultado.Value.TotalPartidas);
    }

    [Fact]
    public async Task Usuario_sin_estadisticas_devuelve_no_encontradas()
    {
        var caso = new ObtenerEstadisticasUsuario(
            new FakeEstadisticasRepository(),
            new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EstadisticasNoEncontradas, resultado.Error!.Value.Code);
    }

    private static EstadisticasUsuarioDatos Estadisticas(int idUsuario) => new()
    {
        IdUsuario = idUsuario,
        TotalPartidas = 3,
        PartidasGanadas = 2,
        PartidasEmpatadas = 0,
        PartidasPerdidas = 1,
    };
}