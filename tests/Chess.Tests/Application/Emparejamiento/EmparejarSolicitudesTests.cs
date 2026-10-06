using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Emparejamiento;

public class EmparejarSolicitudesTests
{
    private static EmparejarSolicitudes CrearCaso(
        FakeEmparejamientoRepository emparejamiento,
        FakeUsuarioRepository usuarios,
        FakePartidaRepository partidas,
        FakeTransaccionBaseDatos? transaccion = null)
    {
        var tx = transaccion ?? new FakeTransaccionBaseDatos();
        var crearPartida = new CrearPartida(partidas, usuarios, tx);
        return new EmparejarSolicitudes(emparejamiento, crearPartida, tx);
    }

    private static SolicitudEmparejamientoDatos Pendiente(
        int id, int idUsuario, DateTime fecha, int idConfiguracion = 1) =>
        new(id, idUsuario, 1, 1, idConfiguracion, EstadoSolicitudEmparejamiento.Pendiente, fecha, null);

    [Fact]
    public async Task Sin_oponente_disponible_deja_la_solicitud_pendiente()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(Pendiente(5, 7, DateTime.UtcNow.AddMinutes(-2)));
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(idSolicitud: 5);

        Assert.True(resultado.IsSuccess);
        Assert.False(resultado.Value!.OponenteEncontrado);
        var solicitud = Assert.Single(emparejamiento.Solicitudes);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, solicitud.Estado);
        Assert.Null(solicitud.FechaAtencion);
        Assert.Empty(emparejamiento.Emparejamientos);
    }

    [Fact]
    public async Task Dos_solicitudes_compatibles_se_cruzan_de_forma_completa()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(Pendiente(10, 8, DateTime.UtcNow.AddMinutes(-5)))   // candidata (usuario 8)
            .ConSolicitud(Pendiente(5, 7, DateTime.UtcNow.AddMinutes(-1)));   // propia (usuario 7)
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(7, "ana@correo.dev", "fake:x")
            .ConUsuario(8, "bob@correo.dev", "fake:x");
        var partidas = new FakePartidaRepository();
        var caso = CrearCaso(emparejamiento, usuarios, partidas);

        var resultado = await caso.EjecutarAsync(idSolicitud: 5);

        Assert.True(resultado.IsSuccess);
        var cruce = resultado.Value!;
        Assert.True(cruce.OponenteEncontrado);
        Assert.Equal(8, cruce.IdOponente);
        Assert.Equal(Color.Black, cruce.ColorDelUsuario);

        // Una sola partida con exactamente dos participantes y colores distintos.
        var partida = Assert.Single(partidas.Partidas);
        Assert.Equal(2, partidas.Participantes.Count);
        Assert.Equal(Color.White, partidas.Participantes[0].Color);
        Assert.Equal(Color.Black, partidas.Participantes[1].Color);
        Assert.Single(partidas.Participantes, p => p.IdUsuario == 7);
        Assert.Single(partidas.Participantes, p => p.IdUsuario == 8);
        Assert.Equal(partida.Id, cruce.IdPartida);

        // Ambas solicitudes quedan Emparejada con FechaAtencion y el emparejamiento
        // queda relacionado con la partida (dos entradas: una por extremo).
        Assert.Equal(2, emparejamiento.Solicitudes.Count(s => s.Estado == EstadoSolicitudEmparejamiento.Emparejada));
        Assert.All(emparejamiento.Solicitudes, s => Assert.NotNull(s.FechaAtencion));
        var emparejamientoFilas = emparejamiento.Emparejamientos;
        Assert.Equal(2, emparejamientoFilas.Count);
        Assert.All(emparejamientoFilas, e => Assert.Equal(partida.Id, e.IdPartida));
    }

    [Fact]
    public async Task Una_solicitud_no_se_empareja_consigo_misma()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(Pendiente(5, 7, DateTime.UtcNow.AddMinutes(-3)))
            .ConSolicitud(Pendiente(6, 7, DateTime.UtcNow.AddMinutes(-1)));   // mismo usuario, otra solicitud
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(idSolicitud: 5);

        Assert.True(resultado.IsSuccess);
        Assert.False(resultado.Value!.OponenteEncontrado);
        Assert.Empty(emparejamiento.Emparejamientos);
    }

    [Fact]
    public async Task La_solicitud_pendiente_mas_antigua_es_la_candidata()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(Pendiente(2, 9, DateTime.UtcNow.AddMinutes(-10)))   // más antigua → gana
            .ConSolicitud(Pendiente(3, 8, DateTime.UtcNow.AddMinutes(-2)))    // más nueva
            .ConSolicitud(Pendiente(1, 7, DateTime.UtcNow.AddMinutes(-1)));   // propia (a cruzar)
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(7, "ana@correo.dev", "fake:x")
            .ConUsuario(8, "bob@correo.dev", "fake:x")
            .ConUsuario(9, "carol@correo.dev", "fake:x");
        var partidas = new FakePartidaRepository();
        var caso = CrearCaso(emparejamiento, usuarios, partidas);

        var resultado = await caso.EjecutarAsync(idSolicitud: 1);

        Assert.True(resultado.IsSuccess);
        Assert.Equal(9, resultado.Value!.IdOponente);
        var partida = Assert.Single(partidas.Partidas);
        Assert.Single(partidas.Participantes, p => p.IdUsuario == 9 && p.Color == Color.White);
        Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada,
            emparejamiento.Solicitudes.First(s => s.Id == 2).Estado);
        Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente,
            emparejamiento.Solicitudes.First(s => s.Id == 3).Estado);
    }

    [Fact]
    public async Task Solicitudes_incompatibles_no_se_cruzan()
    {
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(Pendiente(5, 8, DateTime.UtcNow.AddMinutes(-2), idConfiguracion: 99))
            .ConSolicitud(Pendiente(1, 7, DateTime.UtcNow.AddMinutes(-1)));
        var usuarios = new FakeUsuarioRepository()
            .ConUsuario(7, "ana@correo.dev", "fake:x")
            .ConUsuario(8, "bob@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(idSolicitud: 1);

        Assert.True(resultado.IsSuccess);
        Assert.False(resultado.Value!.OponenteEncontrado);
        Assert.Empty(emparejamiento.Emparejamientos);
    }

    [Fact]
    public async Task Solicitud_ya_atendida_no_se_empareja()
    {
        var emparejamiento = new FakeEmparejamientoRepository().ConSolicitud(
            Pendiente(5, 7, DateTime.UtcNow.AddMinutes(-2)) with
            {
                Estado = EstadoSolicitudEmparejamiento.Emparejada,
                FechaAtencion = DateTime.UtcNow,
            });
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x");
        var caso = CrearCaso(emparejamiento, usuarios, new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(idSolicitud: 5);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.SolicitudYaAtendida, resultado.Error!.Value.Code);
        Assert.Empty(emparejamiento.Emparejamientos);
    }

    [Fact]
    public async Task Solicitud_inexistente_devuelve_error()
    {
        var caso = CrearCaso(new FakeEmparejamientoRepository(), new FakeUsuarioRepository(), new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(idSolicitud: 999);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Si_falla_la_creacion_de_partida_no_queda_emparejamiento_parcial()
    {
        // La candidata existe en la solicitud pero su usuario no existe: CrearPartida
        // falla y no debe quedar ni emparejamiento ni solicitudes modificadas.
        var emparejamiento = new FakeEmparejamientoRepository()
            .ConSolicitud(Pendiente(5, 8, DateTime.UtcNow.AddMinutes(-2)))
            .ConSolicitud(Pendiente(1, 7, DateTime.UtcNow.AddMinutes(-1)));
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:x"); // falta el 8
        var partidas = new FakePartidaRepository();
        var caso = CrearCaso(emparejamiento, usuarios, partidas);

        var resultado = await caso.EjecutarAsync(idSolicitud: 1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
        Assert.Empty(partidas.Partidas);
        Assert.Empty(emparejamiento.Emparejamientos);
        Assert.All(emparejamiento.Solicitudes, s =>
        {
            Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, s.Estado);
            Assert.Null(s.FechaAtencion);
        });
    }
}