using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class SolicitarEmparejamientoTests
{
    private static SolicitarEmparejamiento CrearCaso(
        FakeEmparejamientoRepository emparejamiento,
        FakeUsuarioRepository usuarios,
        FakeCurrentUser actual,
        FakePartidaRepository? partidas = null)
    {
        var transaccion = new FakeTransaccionBaseDatos();
        var crearPartida = new CrearPartida(partidas ?? new FakePartidaRepository(), usuarios, transaccion);
        var emparejar = new EmparejarSolicitudes(emparejamiento, crearPartida, transaccion);
        return new SolicitarEmparejamiento(emparejamiento, usuarios, actual, emparejar, transaccion);
    }

    private static SolicitarEmparejamientoCommand PeticionValida(int idConfiguracion = 1) =>
        new(IdTipoPartida: 1, IdModalidadPartida: 1, IdConfiguracionPartida: idConfiguracion);

    [Fact]
    public async Task Solicitar_con_usuario_autenticado_crea_solicitud_pendiente()
    {
        var emparejamiento = new FakeEmparejamientoRepository();
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, dto.Solicitud.Estado);
        Assert.Null(dto.Solicitud.IdPartida);
        Assert.Null(dto.Emparejamiento);

        var creada = Assert.Single(emparejamiento.Solicitudes);
        Assert.Equal(7, creada.IdUsuario);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, creada.Estado);
    }

    [Fact]
    public async Task Solicitar_sin_usuario_autenticado_devuelve_error()
    {
        var caso = CrearCaso(new FakeEmparejamientoRepository(), new FakeUsuarioRepository(), new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitar_con_usuario_inexistente_devuelve_error()
    {
        var caso = CrearCaso(new FakeEmparejamientoRepository(), new FakeUsuarioRepository(), new FakeCurrentUser(99));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitar_con_usuario_inactivo_devuelve_error()
    {
        var usuarios = new FakeUsuarioRepository();
        usuarios.Usuarios.Add(new UsuarioDatos(7, "Ana", "ana@correo.dev", "fake:x", IdEstadoUsuario: 2, 1));
        var caso = CrearCaso(new FakeEmparejamientoRepository(), usuarios, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInactivo, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitar_con_parametros_invalidos_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConParametrosInvalidos();
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.ParametrosPartidaInvalidos, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Solicitar_con_solicitud_pendiente_duplicada_devuelve_error()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            new SolicitudEmparejamientoDatos(
                5, 7, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow, null));
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakeCurrentUser(7));

        // Solicitud con configuración distinta: duplicado incompatible.
        var resultado = await caso.EjecutarAsync(new SolicitarEmparejamientoCommand(1, 1, 2));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.SolicitudDuplicada, resultado.Error!.Value.Code);
        Assert.Single(emparejamiento.Solicitudes);
    }

    [Fact]
    public async Task La_identidad_de_la_solicitud_procede_de_ICurrentUser_no_del_cliente()
    {
        // El comando no lleva IdUsuario: el cliente no puede elegir de quién es la solicitud.
        var emparejamiento = new FakeEmparejamientoRepository();
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsSuccess);
        var creada = Assert.Single(emparejamiento.Solicitudes);
        Assert.Equal(7, creada.IdUsuario);
    }

    [Fact]
    public async Task Solicitar_con_oponente_pendiente_compatible_cruza_y_crea_emparejamiento()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            new SolicitudEmparejamientoDatos(
                5, 8, 1, 1, 1, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-1), null));
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(7, "ana@correo.dev", "fake:x")
            .ConUsuario(8, "bob@correo.dev", "fake:x");
        var partidas = new FakePartidaRepository();
        var caso = CrearCaso(emparejamiento, usuarios, new FakeCurrentUser(7), partidas);

        var resultado = await caso.EjecutarAsync(PeticionValida());

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;
        Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada, dto.Solicitud.Estado);
        Assert.NotNull(dto.Solicitud.IdPartida);
        Assert.NotNull(dto.Emparejamiento);
        Assert.Equal(8, dto.Emparejamiento.IdOponente);
        Assert.Equal(Color.Black, dto.Emparejamiento.ColorDelUsuario);

        // Una sola partida con dos participantes y ambas solicitudes procesadas.
        var partida = Assert.Single(partidas.Partidas);
        Assert.Equal(2, partidas.Participantes.Count);
        Assert.Equal(2, emparejamiento.Solicitudes.Count(s => s.Estado == EstadoSolicitudEmparejamiento.Emparejada));
        Assert.Equal(2, emparejamiento.Emparejamientos.Count);
    }
}