using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Tests.Application.Fakes;

/// <summary>Fake de hashing: reversible y determinista, sin criptografía real.</summary>
public sealed class FakeContrasenaHasher : IContrasenaHasher
{
    public string HashContrasena(string contrasena) => $"fake:{contrasena}";

    public bool VerificarContrasena(string contrasena, string hash) => hash == $"fake:{contrasena}";
}

/// <summary>
/// Fake de transacciones: ejecuta la operación sin transacción real (los fakes
/// en memoria son atómicos por naturaleza). La implementación de infraestructura
/// materializa el límite transaccional con BeginTransaction de EF Core.
/// </summary>
public sealed class FakeTransaccionBaseDatos : ITransaccionBaseDatos
{
    public Task<T> EjecutarEnTransaccionAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default) =>
        operacion();
}

/// <summary>Fake en memoria de <see cref="IUsuarioRepository"/>.</summary>
public sealed class FakeUsuarioRepository : IUsuarioRepository
{
    public List<UsuarioDatos> Usuarios { get; } = [];

    private int _siguienteId = 1;

    public Task<UsuarioDatos?> BuscarPorCorreoAsync(string correo, CancellationToken ct = default) =>
        Task.FromResult(Usuarios.FirstOrDefault(u =>
            string.Equals(u.Correo, correo, StringComparison.OrdinalIgnoreCase)));

    public Task<UsuarioDatos?> BuscarPorIdAsync(int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == idUsuario));

    public Task<bool> EstaActivoAsync(int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Usuarios.Any(u =>
            u.Id == idUsuario
            && u.Estatus == 1
            && u.IdEstadoUsuario == ParametrosAplicacion.IdEstadoUsuarioActivo));

    public Task ActualizarHashAsync(int idUsuario, string nuevoHash, CancellationToken ct = default)
    {
        var indice = Usuarios.FindIndex(u => u.Id == idUsuario);
        if (indice >= 0)
        {
            Usuarios[indice] = Usuarios[indice] with { ContrasenaHash = nuevoHash };
        }

        return Task.CompletedTask;
    }

    public Task<int> AgregarAsync(UsuarioDatos usuario, CancellationToken ct = default)
    {
        var id = usuario.Id == 0 ? _siguienteId++ : usuario.Id;
        Usuarios.Add(usuario with { Id = id });
        return Task.FromResult(id);
    }

    public FakeUsuarioRepository ConUsuario(int id, string correo, string contrasenaHash)
    {
        Usuarios.Add(new UsuarioDatos(id, "Usuario " + id, correo, contrasenaHash, 1, 1));
        _siguienteId = Math.Max(_siguienteId, id + 1);
        return this;
    }
}

/// <summary>Fake en memoria de <see cref="ISesionUsuarioRepository"/> (Ronda U).</summary>
public sealed class FakeSesionUsuarioRepository : ISesionUsuarioRepository
{
    public List<SesionUsuarioDatos> Sesiones { get; } = [];

    /// <summary>jtis cerrados (marca inactiva en memoria).</summary>
    public HashSet<string> Cerradas { get; } = [];

    public Task AgregarAsync(SesionUsuarioDatos sesion, CancellationToken ct = default)
    {
        Sesiones.Add(sesion);
        return Task.CompletedTask;
    }

    public Task<bool> SesionActivaAsync(string jti, int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Sesiones.Any(s =>
            s.Token == jti && s.IdUsuario == idUsuario && !Cerradas.Contains(s.Token)));

    public Task<int> CerrarPorJtiAsync(string jti, int idUsuario, CancellationToken ct = default)
    {
        var afectadas = Sesiones.Count(s => s.Token == jti && s.IdUsuario == idUsuario && Cerradas.Add(s.Token));
        return Task.FromResult(afectadas);
    }

    public Task<int> CerrarTodasAsync(int idUsuario, CancellationToken ct = default)
    {
        var afectadas = 0;
        foreach (var sesion in Sesiones.Where(s => s.IdUsuario == idUsuario))
        {
            if (Cerradas.Add(sesion.Token))
            {
                afectadas++;
            }
        }

        return Task.FromResult(afectadas);
    }

    public Task<int> LimpiarExpiradasAsync(int idUsuario, DateTime ahora, CancellationToken ct = default)
    {
        var eliminadas = Sesiones.RemoveAll(s => s.IdUsuario == idUsuario && s.FechaExpiracion <= ahora);
        return Task.FromResult(eliminadas);
    }
}

/// <summary>Fake en memoria de <see cref="IPartidaRepository"/>.</summary>
public sealed class FakePartidaRepository : IPartidaRepository
{
    public List<PartidaDatos> Partidas { get; } = [];

    public List<ParticipantePartidaDatos> Participantes { get; } = [];

    public List<ConfiguracionPartidaDatos> Configuraciones { get; } = [];

    private int _siguienteId = 1;

    public Task<PartidaDatos?> ObtenerPorIdAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(Partidas.FirstOrDefault(p => p.Id == idPartida));

    /// <summary>Fake del bloqueo: en memoria no hay que esperar, se devuelve igual que la
    /// consulta normal (la concurrencia real se valida en tests de integración).</summary>
    public Task<PartidaDatos?> ObtenerPorIdConBloqueoAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(Partidas.FirstOrDefault(p => p.Id == idPartida));

    public Task<int> AgregarAsync(PartidaDatos partida, CancellationToken ct = default)
    {
        var id = partida.Id == 0 ? _siguienteId++ : partida.Id;
        Partidas.Add(partida with { Id = id });
        return Task.FromResult(id);
    }

    public Task ActualizarAsync(PartidaDatos partida, CancellationToken ct = default)
    {
        var indice = Partidas.FindIndex(p => p.Id == partida.Id);
        if (indice >= 0)
            Partidas[indice] = partida;
        return Task.CompletedTask;
    }

    public Task AgregarParticipanteAsync(ParticipantePartidaDatos participante, CancellationToken ct = default)
    {
        Participantes.Add(participante);
        return Task.CompletedTask;
    }

    public Task<ParticipantePartidaDatos?> ObtenerParticipanteAsync(int idPartida, int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Participantes.FirstOrDefault(pp => pp.IdPartida == idPartida && pp.IdUsuario == idUsuario));

    public Task<List<ParticipacionPartidaDatos>> ObtenerParticipacionesPorUsuarioAsync(int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Participantes
            .Where(pp => pp.IdUsuario == idUsuario)
            .Select(pp => new ParticipacionPartidaDatos(Partidas.First(p => p.Id == pp.IdPartida), pp.Color))
            .ToList());

    public Task<ParticipantePartidaDatos?> ObtenerParticipantePorColorAsync(int idPartida, Color color, CancellationToken ct = default) =>
        Task.FromResult(Participantes.FirstOrDefault(pp => pp.IdPartida == idPartida && pp.Color == color));

    public Task<List<int>> ObtenerIdsEnCursoAsync(CancellationToken ct = default) =>
        Task.FromResult(Partidas.Where(p => p.Estado == EstadoPartida.EnCurso).Select(p => p.Id).ToList());

    public Task<ConfiguracionPartidaDatos?> BuscarConfiguracionPartidaAsync(int idConfiguracionPartida, CancellationToken ct = default) =>
        Task.FromResult(Configuraciones.FirstOrDefault(c => c.Id == idConfiguracionPartida));

    public List<EventoPartidaDatos> EventosPartida { get; } = [];

    public Task AgregarEventoPartidaAsync(EventoPartidaDatos evento, CancellationToken ct = default)
    {
        EventosPartida.Add(evento);
        return Task.CompletedTask;
    }

    public Task<List<EventoPartidaDatos>> ObtenerEventosPartidaAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(EventosPartida.Where(e => e.IdPartida == idPartida).ToList());

    public Task<(List<ParticipacionConConfiguracion> Items, int Total)> ObtenerParticipacionesTerminadasPaginadasAsync(
        int idUsuario,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var resultados = new List<ParticipacionConConfiguracion>();
        foreach (var pp in Participantes.Where(p => p.IdUsuario == idUsuario))
        {
            var p = Partidas.FirstOrDefault(x => x.Id == pp.IdPartida);
            if (p is null || p.Estado != EstadoPartida.Finalizada)
            {
                continue;
            }
            var cfg = Configuraciones.FirstOrDefault(c => c.Id == p.IdConfiguracionPartida);
            resultados.Add(new ParticipacionConConfiguracion(p, pp.Color, cfg));
        }
        var ordenado = resultados
            .OrderByDescending(r => r.Partida.FechaFin ?? DateTime.MinValue)
            .ThenByDescending(r => r.Partida.Id)
            .ToList();
        var skip = (page <= 0 ? 0 : page - 1) * pageSize;
        var pag = ordenado.Skip(skip).Take(pageSize).ToList();
        return Task.FromResult((pag, ordenado.Count));
    }

    public FakePartidaRepository ConConfiguracionPartida(ConfiguracionPartidaDatos configuracion)
    {
        Configuraciones.Add(configuracion);
        return this;
    }

    public FakePartidaRepository ConPartida(PartidaDatos partida)
    {
        Partidas.Add(partida);
        _siguienteId = Math.Max(_siguienteId, partida.Id + 1);
        return this;
    }

    public FakePartidaRepository ConParticipante(int idPartida, int idUsuario, Color color)
    {
        Participantes.Add(new ParticipantePartidaDatos(idPartida, idUsuario, color));
        return this;
    }
}

/// <summary>Fake en memoria de <see cref="IMovimientoRepository"/>.</summary>
public sealed class FakeMovimientoRepository : IMovimientoRepository
{
    public List<MovimientoDatos> Movimientos { get; } = [];

    public Task<MovimientoDatos?> ObtenerUltimoAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(Movimientos
            .Where(m => m.IdPartida == idPartida)
            .OrderByDescending(m => m.Numero)
            .FirstOrDefault());

    public Task<List<MovimientoDatos>> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(Movimientos
            .Where(m => m.IdPartida == idPartida)
            .OrderBy(m => m.Numero)
            .ToList());

    public Task<MovimientoDatos?> ObtenerPorNumeroAsync(int idPartida, int numero, CancellationToken ct = default) =>
        Task.FromResult(Movimientos.FirstOrDefault(m => m.IdPartida == idPartida && m.Numero == numero));

    public Task AgregarAsync(MovimientoDatos movimiento, CancellationToken ct = default)
    {
        Movimientos.Add(movimiento);
        return Task.CompletedTask;
    }

    public FakeMovimientoRepository ConMovimiento(int idPartida, int numero, string notacion, string fen, Color color)
    {
        Movimientos.Add(new MovimientoDatos(
            idPartida, numero, notacion, fen, 1, color, TipoMovimiento.Normal, "e2", "e4", null));
        return this;
    }
}

/// <summary>Fake en memoria de <see cref="IRelojPartidaRepository"/>.</summary>
public sealed class FakeRelojPartidaRepository : IRelojPartidaRepository
{
    public List<RelojPartidaDatos> Relojes { get; } = [];

    public List<EventoRelojDatos> Eventos { get; } = [];

    private int _siguienteRelojId = 1;
    private int _siguienteEventoId = 1;

    public Task<int> AgregarAsync(RelojPartidaInicial reloj, CancellationToken ct = default)
    {
        var id = _siguienteRelojId++;
        Relojes.Add(new RelojPartidaDatos(id, reloj.IdPartida, reloj.TiempoInicial, reloj.Incremento, reloj.TiempoInicial, reloj.TiempoInicial));
        return Task.FromResult(id);
    }

    public Task<RelojPartidaDatos?> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default) =>
        Task.FromResult(Relojes.FirstOrDefault(r => r.IdPartida == idPartida));

    public Task ActualizarTiemposAsync(int idRelojPartida, int tiempoBlanco, int tiempoNegro, CancellationToken ct = default)
    {
        var indice = Relojes.FindIndex(r => r.IdRelojPartida == idRelojPartida);
        if (indice >= 0)
            Relojes[indice] = Relojes[indice] with { TiempoBlanco = tiempoBlanco, TiempoNegro = tiempoNegro };
        return Task.CompletedTask;
    }

    public Task<int> AgregarEventoAsync(int idRelojPartida, EventoRelojNuevo evento, CancellationToken ct = default)
    {
        var id = _siguienteEventoId++;
        Eventos.Add(new EventoRelojDatos(id, idRelojPartida, evento.IdUsuario, evento.IdTipoEventoReloj, evento.TiempoRestante, evento.FechaEvento));
        return Task.FromResult(id);
    }

    public Task<EventoRelojDatos?> ObtenerUltimoEventoAsync(int idRelojPartida, CancellationToken ct = default) =>
        Task.FromResult(Eventos
            .Where(e => e.IdRelojPartida == idRelojPartida)
            .OrderByDescending(e => e.FechaEvento)
            .ThenByDescending(e => e.Id)
            .FirstOrDefault());

    public FakeRelojPartidaRepository ConReloj(RelojPartidaDatos reloj)
    {
        Relojes.Add(reloj);
        _siguienteRelojId = Math.Max(_siguienteRelojId, reloj.IdRelojPartida + 1);
        return this;
    }

    public FakeRelojPartidaRepository ConEvento(EventoRelojDatos evento)
    {
        Eventos.Add(evento);
        _siguienteEventoId = Math.Max(_siguienteEventoId, evento.Id + 1);
        return this;
    }
}

/// <summary>Fake de identidad autenticada: devuelve el Id configurado.</summary>
public sealed class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(int? idUsuario = null) => IdUsuario = idUsuario;

    public int? IdUsuario { get; set; }

    public FakeCurrentUser ConUsuario(int id)
    {
        IdUsuario = id;
        return this;
    }
}

/// <summary>Fake en memoria de <see cref="IEmparejamientoRepository"/>.</summary>
public sealed class FakeEmparejamientoRepository : IEmparejamientoRepository
{
    public List<SolicitudEmparejamientoDatos> Solicitudes { get; } = [];

    /// <summary>
    /// Emparejamientos indexados por solicitud: cada cruce agrega una entrada por
    /// cada extremo para que la consulta solicitud→partida funcione con el mismo
    /// contrato in-memory que el repositorio real.
    /// </summary>
    public List<EmparejamientoDatos> Emparejamientos { get; } = [];

    /// <summary>Resultado de <see cref="ParametrosPartidaValidosAsync"/> (true por defecto).</summary>
    public bool ParametrosValidos { get; set; } = true;

    private int _siguienteId = 1;

    public Task<SolicitudEmparejamientoDatos?> BuscarSolicitudPendienteAsync(int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Solicitudes.FirstOrDefault(s =>
            s.IdUsuario == idUsuario && s.Estado == EstadoSolicitudEmparejamiento.Pendiente));

    public Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudAsync(int idSolicitud, CancellationToken ct = default) =>
        Task.FromResult(Solicitudes.FirstOrDefault(s => s.Id == idSolicitud));

    public Task<SolicitudEmparejamientoDatos?> BuscarUltimaSolicitudAsync(int idUsuario, CancellationToken ct = default) =>
        Task.FromResult(Solicitudes
            .Where(s => s.IdUsuario == idUsuario)
            .OrderByDescending(s => s.Id)
            .FirstOrDefault());

    public Task<int> AgregarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default)
    {
        var id = solicitud.Id == 0 ? _siguienteId++ : solicitud.Id;
        Solicitudes.Add(solicitud with { Id = id });
        return Task.FromResult(id);
    }

    public Task ActualizarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default)
    {
        var indice = Solicitudes.FindIndex(s => s.Id == solicitud.Id);
        if (indice >= 0)
            Solicitudes[indice] = solicitud;
        return Task.CompletedTask;
    }

    public Task<EmparejamientoDatos?> BuscarEmparejamientoPorSolicitudAsync(int idSolicitud, CancellationToken ct = default) =>
        Task.FromResult(Emparejamientos.FirstOrDefault(e => e.IdSolicitud == idSolicitud));

    public Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudParaEmparejarAsync(int idSolicitud, CancellationToken ct = default) =>
        Task.FromResult(Solicitudes.FirstOrDefault(s => s.Id == idSolicitud));

    public Task<SolicitudEmparejamientoDatos?> BuscarSolicitudCompatiblePendienteAsync(
        int idSolicitud,
        int idUsuario,
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default) =>
        Task.FromResult(Solicitudes
            .Where(s => s.Id != idSolicitud
                && s.IdUsuario != idUsuario
                && s.Estado == EstadoSolicitudEmparejamiento.Pendiente
                && s.IdTipoPartida == idTipoPartida
                && s.IdModalidadPartida == idModalidadPartida
                && s.IdConfiguracionPartida == idConfiguracionPartida)
            .OrderBy(s => s.FechaSolicitud)
            .ThenBy(s => s.Id)
            .FirstOrDefault());

    public Task<bool> ParametrosPartidaValidosAsync(
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default) =>
        Task.FromResult(ParametrosValidos);

    public Task AgregarEmparejamientoAsync(EmparejamientoNuevoDatos emparejamiento, CancellationToken ct = default)
    {
        Emparejamientos.Add(new EmparejamientoDatos(emparejamiento.IdSolicitud1, emparejamiento.IdPartida));
        Emparejamientos.Add(new EmparejamientoDatos(emparejamiento.IdSolicitud2, emparejamiento.IdPartida));
        return Task.CompletedTask;
    }

    public FakeEmparejamientoRepository ConSolicitud(SolicitudEmparejamientoDatos solicitud)
    {
        Solicitudes.Add(solicitud);
        _siguienteId = Math.Max(_siguienteId, solicitud.Id + 1);
        return this;
    }

    public FakeEmparejamientoRepository ConEmparejamiento(int idSolicitud, int idPartida)
    {
        Emparejamientos.Add(new EmparejamientoDatos(idSolicitud, idPartida));
        return this;
    }

    public FakeEmparejamientoRepository ConParametrosInvalidos()
    {
        ParametrosValidos = false;
        return this;
    }
}