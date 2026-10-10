using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.Catalogos;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class ConsultarMiEmparejamientoTests
{
    [Fact]
    public async Task Sin_solicitudes_devuelve_error()
    {
        var caso = new ConsultarMiEmparejamiento(new FakeEmparejamientoRepository(), new FakePartidaRepository(), new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Devuelve_la_solicitud_mas_reciente_del_usuario_autenticado()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                2, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Cancelada, DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow))
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                1, 8, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-3), null));
        var caso = new ConsultarMiEmparejamiento(emparejamiento, new FakePartidaRepository(), new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, resultado.Value!.IdSolicitud);
        Assert.Equal(EstadoSolicitudEmparejamiento.Cancelada, resultado.Value.Estado);
    }

    [Fact]
    public async Task Solicitud_emparejada_incluye_la_partida_si_esta_en_curso()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                2, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Emparejada, DateTime.UtcNow, DateTime.UtcNow))
            .ConEmparejamiento(2, 42);
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.EnCurso(42));
        var caso = new ConsultarMiEmparejamiento(emparejamiento, partidas, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada, resultado.Value!.Estado);
        Assert.Equal(42, resultado.Value.IdPartida);
    }

    [Fact]
    public async Task Solicitud_emparejada_con_partida_finalizada_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                2, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Emparejada, DateTime.UtcNow, DateTime.UtcNow))
            .ConEmparejamiento(2, 42);
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.Finalizada(42));
        var caso = new ConsultarMiEmparejamiento(emparejamiento, partidas, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Sin_usuario_autenticado_devuelve_error()
    {
        var caso = new ConsultarMiEmparejamiento(new FakeEmparejamientoRepository(), new FakePartidaRepository(), new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }
}