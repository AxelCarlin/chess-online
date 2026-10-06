using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class FinalizarPartidaPorTiempoTests
{
    [Fact]
    public async Task Tiempo_agotado_del_blanco_finaliza_con_victoria_negras()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository();
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 0, 5, 300))
            .ConEvento(new EventoRelojDatos(5, 10, 2, (int)TipoEventoReloj.Iniciado, 5, ahora.AddSeconds(-30)));
        var caso = new FinalizarPartidaPorTiempo(partidas, movimientos, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsSuccess);
        var estado = resultado.Value!;
        Assert.Equal(EstadoPartida.Finalizada, estado.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, estado.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, estado.Motivo);

        var reloj = Assert.Single(relojes.Relojes);
        Assert.Equal(0, reloj.TiempoBlanco);
        Assert.Equal(300, reloj.TiempoNegro);

        var agotado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.TiempoAgotado);
        Assert.Equal(2, agotado.IdUsuario);
        Assert.Equal(0, agotado.TiempoRestante);

        var partidaGuardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, partidaGuardada.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, partidaGuardada.Resultado);
    }

    [Fact]
    public async Task Tiempo_agotado_del_negro_finaliza_con_victoria_blancas()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Tras 1.e4 el turno es del negro.
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", Color.White);
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 0, 300, 5))
            .ConEvento(new EventoRelojDatos(6, 10, 3, (int)TipoEventoReloj.Iniciado, 5, ahora.AddSeconds(-30)));
        var caso = new FinalizarPartidaPorTiempo(partidas, movimientos, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(ResultadoPartida.VictoriaBlancas, resultado.Value!.Resultado);
        var agotado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.TiempoAgotado);
        Assert.Equal(3, agotado.IdUsuario);
    }

    [Fact]
    public async Task Tiempo_no_agotado_no_finaliza()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository();
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 0, 300, 300))
            .ConEvento(new EventoRelojDatos(5, 10, 2, (int)TipoEventoReloj.Iniciado, 300, ahora.AddSeconds(-10)));
        var caso = new FinalizarPartidaPorTiempo(partidas, movimientos, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
        Assert.Equal(EstadoPartida.EnCurso, Assert.Single(partidas.Partidas).Estado);
    }

    [Fact]
    public async Task Partida_finalizada_no_se_finaliza_dos_veces()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository();
        var relojes = new FakeRelojPartidaRepository();
        var caso = new FinalizarPartidaPorTiempo(partidas, movimientos, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }
}
