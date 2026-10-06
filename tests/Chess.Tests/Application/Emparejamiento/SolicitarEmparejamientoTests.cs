using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.Catalogos;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class SolicitarEmparejamientoTests
{
    [Fact]
    public async Task Solicitar_emparejamiento_valido_crea_solicitud_pendiente()
    {
        var emparejamiento = new FakeEmparejamientoRepository();
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = new SolicitarEmparejamiento(emparejamiento, usuarios);

        var resultado = await caso.EjecutarAsync(new SolicitarEmparejamientoCommand(7, 1, 1, 1));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.IdSolicitud > 0);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, resultado.Value.Estado);
        Assert.Null(resultado.Value.IdPartida);

        var creada = Assert.Single(emparejamiento.Solicitudes);
        Assert.Equal(7, creada.IdUsuario);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, creada.Estado);
    }

    [Fact]
    public async Task Solicitar_con_usuario_inexistente_devuelve_error()
    {
        var caso = new SolicitarEmparejamiento(new FakeEmparejamientoRepository(), new FakeUsuarioRepository());

        var resultado = await caso.EjecutarAsync(new SolicitarEmparejamientoCommand(99, 1, 1, 1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitar_con_solicitud_pendiente_duplicada_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            new Chess.Application.Abstractions.Persistence.SolicitudEmparejamientoDatos(
                5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow, null));
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = new SolicitarEmparejamiento(emparejamiento, usuarios);

        var resultado = await caso.EjecutarAsync(new SolicitarEmparejamientoCommand(7, 1, 1, 1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.SolicitudDuplicada, resultado.Error!.Value.Code);
        Assert.Single(emparejamiento.Solicitudes);
    }
}