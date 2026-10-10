using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class ForzarCierrePartidaTests
{
    [Fact]
    public async Task Participante_puede_forzar_cierre_de_partida_en_curso()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 7, Color.White);
        var caso = new ForzarCierrePartida(partidas, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, guardada.Estado);
        Assert.Equal(ResultadoPartida.Tablas, guardada.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.Tablas, guardada.MotivoFinalizacion);
    }

    [Fact]
    public async Task Si_partida_ya_esta_finalizada_devuelve_exito_idempotente()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1));
        var caso = new ForzarCierrePartida(partidas, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(1));

        Assert.True(resultado.IsSuccess);
    }

    [Fact]
    public async Task Usuario_no_participante_ni_solicitante_devuelve_error()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new ForzarCierrePartida(partidas, new FakeCurrentUser(99));

        var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Sin_usuario_autenticado_devuelve_error()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.EnCurso(1));
        var caso = new ForzarCierrePartida(partidas, new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitante_de_emparejamiento_puede_forzar_cierre_aunque_participante_no_este_mapeado()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(10));
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Emparejada, DateTime.UtcNow, DateTime.UtcNow))
            .ConEmparejamiento(5, 10);

        var caso = new ForzarCierrePartida(partidas, new FakeCurrentUser(7), emparejamiento);

        var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(10));

        Assert.True(resultado.IsSuccess);
        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, guardada.Estado);
    }
}
