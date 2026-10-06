using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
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

    [Fact]
    public async Task Crear_partida_con_configuracion_crea_reloj_y_evento_inicial()
    {
        var partidas = new FakePartidaRepository()
            .ConConfiguracionPartida(new ConfiguracionPartidaDatos(1, 300, 2, 1));
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(2, "blanco@correo.dev", "fake:x")
            .ConUsuario(3, "negro@correo.dev", "fake:x");
        var relojes = new FakeRelojPartidaRepository();
        var caso = new CrearPartida(partidas, usuarios, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(new CrearPartidaCommand(2, 3, 1, 1, 1, 1));

        Assert.True(resultado.IsSuccess);
        var reloj = Assert.Single(relojes.Relojes);
        Assert.Equal(resultado.Value!.IdPartida, reloj.IdPartida);
        Assert.Equal(300, reloj.TiempoInicial);
        Assert.Equal(2, reloj.Incremento);
        Assert.Equal(300, reloj.TiempoBlanco);
        Assert.Equal(300, reloj.TiempoNegro);

        var iniciado = Assert.Single(relojes.Eventos);
        Assert.Equal((int)TipoEventoReloj.Iniciado, iniciado.IdTipoEventoReloj);
        Assert.Equal(2, iniciado.IdUsuario); // el blanco arranca con su reloj
        Assert.Equal(300, iniciado.TiempoRestante);

        var relojDto = resultado.Value.Reloj;
        Assert.NotNull(relojDto);
        Assert.Equal(300, relojDto!.TiempoBlancoRestante);
        Assert.Equal(300, relojDto.TiempoNegroRestante);
        Assert.Equal("White", relojDto.ColorActivo);
    }

    [Fact]
    public async Task Crear_partida_sin_configuracion_no_crea_reloj()
    {
        var partidas = new FakePartidaRepository(); // sin configuración registrada
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(2, "blanco@correo.dev", "fake:x")
            .ConUsuario(3, "negro@correo.dev", "fake:x");
        var relojes = new FakeRelojPartidaRepository();
        var caso = new CrearPartida(partidas, usuarios, new FakeTransaccionBaseDatos(), relojes);

        var resultado = await caso.EjecutarAsync(new CrearPartidaCommand(2, 3, 1, 1, 1, 1));

        Assert.True(resultado.IsSuccess);
        Assert.Empty(relojes.Relojes);
        Assert.Empty(relojes.Eventos);
        Assert.Null(resultado.Value!.Reloj);
    }
}