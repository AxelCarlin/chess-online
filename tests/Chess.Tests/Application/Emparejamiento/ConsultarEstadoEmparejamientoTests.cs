using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.Catalogos;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class ConsultarEstadoEmparejamientoTests
{
    [Fact]
    public async Task Consultar_solicitud_pendiente_devuelve_estado_sin_partida()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            new SolicitudEmparejamientoDatos(5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow, null));
        var caso = new ConsultarEstadoEmparejamiento(emparejamiento, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(5));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, resultado.Value!.Estado);
        Assert.Null(resultado.Value.IdPartida);
    }

    [Fact]
    public async Task Consultar_solicitud_emparejada_incluye_la_partida()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(new SolicitudEmparejamientoDatos(
                5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Emparejada, DateTime.UtcNow, DateTime.UtcNow))
            .ConEmparejamiento(5, 42);
        var caso = new ConsultarEstadoEmparejamiento(emparejamiento, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(5));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada, resultado.Value!.Estado);
        Assert.Equal(42, resultado.Value.IdPartida);
    }

    [Fact]
    public async Task Consultar_solicitud_inexistente_devuelve_error()
    {
        var caso = new ConsultarEstadoEmparejamiento(new FakeEmparejamientoRepository(), new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(99));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Consultar_solicitud_de_otro_usuario_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            new SolicitudEmparejamientoDatos(5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow, null));
        var caso = new ConsultarEstadoEmparejamiento(emparejamiento, new FakeCurrentUser(8));

        var resultado = await caso.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Consultar_sin_usuario_autenticado_devuelve_error()
    {
        var caso = new ConsultarEstadoEmparejamiento(new FakeEmparejamientoRepository(), new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }
}