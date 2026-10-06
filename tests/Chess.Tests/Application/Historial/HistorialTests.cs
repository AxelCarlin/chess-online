using Chess.Application.CasosDeUso.Historial;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Historial;

public class HistorialTests
{
    [Fact]
    public async Task Consultar_partidas_del_usuario_devuelve_resumenes_con_color()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConPartida(DatosPartida.EnCurso(2))
            .ConPartida(DatosPartida.EnCurso(3))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 11, Color.Black)
            .ConParticipante(2, 10, Color.Black)
            .ConParticipante(2, 12, Color.White)
            .ConParticipante(3, 13, Color.White)
            .ConParticipante(3, 14, Color.Black);
        var caso = new ConsultarPartidasUsuario(partidas);

        var resultado = await caso.EjecutarAsync(new ConsultarPartidasUsuarioCommand(10));

        Assert.True(resultado.IsSuccess);
        var resumenes = resultado.Value!.OrderBy(r => r.IdPartida).ToList();
        Assert.Equal(2, resumenes.Count);

        var primera = resumenes[0];
        Assert.Equal(1, primera.IdPartida);
        Assert.Equal(Color.White, primera.ColorDelUsuario);
        Assert.Equal(EstadoPartida.Finalizada, primera.Estado);
        Assert.Equal(ResultadoPartida.VictoriaBlancas, primera.Resultado);

        var segunda = resumenes[1];
        Assert.Equal(2, segunda.IdPartida);
        Assert.Equal(Color.Black, segunda.ColorDelUsuario);
        Assert.Equal(EstadoPartida.EnCurso, segunda.Estado);
        Assert.Null(segunda.Resultado);
        Assert.Equal("CODIGO2", segunda.Codigo);
    }

    [Fact]
    public async Task Consultar_partidas_de_usuario_sin_juegos_devuelve_lista_vacia()
    {
        var caso = new ConsultarPartidasUsuario(new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(new ConsultarPartidasUsuarioCommand(99));

        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value!);
    }
}