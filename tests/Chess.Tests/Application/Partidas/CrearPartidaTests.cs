using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class CrearPartidaTests
{
    [Fact]
    public async Task Crear_partida_valida_crea_partida_con_participantes_y_fen_inicial()
    {
        var partidas = new FakePartidaRepository();
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(2, "blanco@correo.dev", "fake:x")
            .ConUsuario(3, "negro@correo.dev", "fake:x");
        var caso = new CrearPartida(partidas, usuarios, new FakeTransaccionBaseDatos());

        var resultado = await caso.EjecutarAsync(new CrearPartidaCommand(2, 3, 1, 1, 1, 1));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.IdPartida > 0);
        Assert.Matches("^[0-9a-f]{8}$", resultado.Value.Codigo);
        Assert.Equal(EstadoPartida.EnCurso, resultado.Value.Estado);
        Assert.Equal(Color.White, resultado.Value.Turno);
        Assert.Equal(Fen.Initial, resultado.Value.Fen);
        Assert.Null(resultado.Value.ColorDelUsuario);
        Assert.False(resultado.Value.Terminada);

        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(resultado.Value.Codigo, guardada.Codigo);
        Assert.Equal(2, partidas.Participantes.Count);
        Assert.Equal(Color.White, partidas.Participantes.Single(p => p.IdUsuario == 2).Color);
        Assert.Equal(Color.Black, partidas.Participantes.Single(p => p.IdUsuario == 3).Color);
    }

    [Fact]
    public async Task Crear_partida_con_mismo_jugador_devuelve_error()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(2, "jugador@correo.dev", "fake:x");
        var caso = new CrearPartida(new FakePartidaRepository(), usuarios, new FakeTransaccionBaseDatos());

        var resultado = await caso.EjecutarAsync(new CrearPartidaCommand(2, 2, 1, 1, 1, 1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Crear_partida_con_jugador_inexistente_devuelve_error()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(2, "blanco@correo.dev", "fake:x");
        var partidas = new FakePartidaRepository();
        var caso = new CrearPartida(partidas, usuarios, new FakeTransaccionBaseDatos());

        var resultado = await caso.EjecutarAsync(new CrearPartidaCommand(2, 3, 1, 1, 1, 1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
        Assert.Empty(partidas.Partidas);
    }
}