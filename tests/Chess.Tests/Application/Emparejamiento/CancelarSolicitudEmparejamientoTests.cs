using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.Catalogos;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class CancelarSolicitudEmparejamientoTests
{
    private static SolicitudEmparejamientoDatos Pendiente(int id, int idUsuario) =>
        new(id, idUsuario, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow, null);

    [Fact]
    public async Task Cancelar_solicitud_pendiente_propia_la_marca_como_cancelada()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(Pendiente(5, 7));
        var caso = new CancelarSolicitudEmparejamiento(emparejamiento, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(5));

        Assert.True(resultado.IsSuccess);
        var actualizada = Assert.Single(emparejamiento.Solicitudes);
        Assert.Equal(EstadoSolicitudEmparejamiento.Cancelada, actualizada.Estado);
        Assert.NotNull(actualizada.FechaAtencion);
    }

    [Fact]
    public async Task Cancelar_sin_usuario_autenticado_devuelve_error()
    {
        var caso = new CancelarSolicitudEmparejamiento(new FakeEmparejamientoRepository(), new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Cancelar_solicitud_inexistente_devuelve_error()
    {
        var caso = new CancelarSolicitudEmparejamiento(new FakeEmparejamientoRepository(), new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(99));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Cancelar_solicitud_de_otro_usuario_devuelve_error()
    {
        // La identidad procede de ICurrentUser: el comando no lleva IdUsuario y el
        // autenticado (8) no es dueño de la solicitud 5 (de 7).
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(Pendiente(5, 7));
        var caso = new CancelarSolicitudEmparejamiento(emparejamiento, new FakeCurrentUser(8));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, emparejamiento.Solicitudes[0].Estado);
    }

    [Fact]
    public async Task Cancelar_solicitud_ya_atendida_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(Pendiente(5, 7) with
        {
            Estado = EstadoSolicitudEmparejamiento.Cancelada,
        });
        var caso = new CancelarSolicitudEmparejamiento(emparejamiento, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.SolicitudYaAtendida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Cancelar_solicitud_ya_emparejada_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(Pendiente(5, 7) with
        {
            Estado = EstadoSolicitudEmparejamiento.Emparejada,
            FechaAtencion = DateTime.UtcNow,
        });
        var caso = new CancelarSolicitudEmparejamiento(emparejamiento, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(5));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.SolicitudYaAtendida, resultado.Error!.Value.Code);
    }
}