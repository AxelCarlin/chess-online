using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class HistorialFase15Tests
{
    [Fact]
    public async Task Usuario_sin_partidas_devuelve_lista_vacia()
    {
        var partidas = new FakePartidaRepository();
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(1);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery());

        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value!.Items);
        Assert.Equal(0, resultado.Value.Total);
    }

    [Fact]
    public async Task Usuario_con_partidas_finalizadas_devuelve_solo_terminadas()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1) with { FechaFin = DateTime.UtcNow.AddDays(-1) })
            .ConPartida(DatosPartida.Finalizada(2) with { FechaFin = DateTime.UtcNow })
            .ConPartida(DatosPartida.EnCurso(3))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 11, Color.Black)
            .ConParticipante(2, 10, Color.Black)
            .ConParticipante(2, 12, Color.White)
            .ConParticipante(3, 10, Color.White);
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", Color.White)
            .ConMovimiento(2, 1, "d2d4", "rnbqkbnr/pppppppp/8/8/3P4/8/PPP1PPPP/RNBQKBNR b KQkq d3 0 1", Color.White);
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery());

        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, resultado.Value!.Items.Count);
    }

    [Fact]
    public async Task Solo_devuelve_partidas_del_usuario()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConPartida(DatosPartida.Finalizada(2))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 11, Color.Black)
            .ConParticipante(2, 20, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery());

        Assert.True(resultado.IsSuccess);
        Assert.Single(resultado.Value!.Items);
        Assert.Equal(1, resultado.Value.Items[0].IdPartida);
    }

    [Fact]
    public async Task Orden_descendente_por_fechafin_y_id()
    {
        var hoy = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1) with { FechaFin = hoy.AddDays(-1), Id = 1 })
            .ConPartida(DatosPartida.Finalizada(2) with { FechaFin = hoy, Id = 2 })
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(2, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery());

        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, resultado.Value!.Items[0].IdPartida);
        Assert.Equal(1, resultado.Value.Items[1].IdPartida);
    }

    [Fact]
    public async Task Paginacion_funciona_correctamente()
    {
        var hoy = DateTime.UtcNow;
        var partidas = new FakePartidaRepository();
        for (int i = 1; i <= 5; i++)
        {
            partidas.ConPartida(DatosPartida.Finalizada(i) with { FechaFin = hoy.AddDays(-i), Id = i })
                    .ConParticipante(i, 10, Color.White);
        }
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery(Page: 2, PageSize: 2));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, resultado.Value!.Items.Count);
        Assert.Equal(5, resultado.Value.Total);
        Assert.Equal(2, resultado.Value.Page);
    }

    [Fact]
    public async Task Page_invalido_se_convierte_a_1()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery(Page: -1, PageSize: 20));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, resultado.Value!.Page);
    }

    [Fact]
    public async Task PageSize_invalido_se_convierte_a_20_o_maximo_100()
    {
        var partidas = new FakePartidaRepository();
        for (int i = 1; i <= 5; i++)
        {
            partidas.ConPartida(DatosPartida.Finalizada(i)).ConParticipante(i, 10, Color.White);
        }
        var movimientos = new FakeMovimientoRepository();
        var usuario = new FakeCurrentUser(10);
        var caso = new HistorialPartidas(partidas, movimientos, usuario);

        var r1 = await caso.EjecutarAsync(new HistorialPartidasQuery(Page: 1, PageSize: 0));
        Assert.True(r1.IsSuccess);
        Assert.Equal(20, r1.Value!.PageSize);

        var r2 = await caso.EjecutarAsync(new HistorialPartidasQuery(Page: 1, PageSize: 200));
        Assert.True(r2.IsSuccess);
        Assert.Equal(100, r2.Value!.PageSize);
    }
}
