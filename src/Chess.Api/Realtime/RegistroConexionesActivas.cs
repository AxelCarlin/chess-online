namespace Chess.Api.Realtime;

/// <summary>
/// Implementación en memoria y segura para hilos de
/// <see cref="IRegistroConexionesActivas"/>. Solo depende de colecciones de la
/// BCL; no persiste nada en PostgreSQL.
/// </summary>
public sealed class RegistroConexionesActivas : IRegistroConexionesActivas
{
    private readonly object _cerrojo = new();

    // connectionId -> idUsuario.
    private readonly Dictionary<string, int> _porConexion = new();

    // connectionId -> jti de la sesión que abrió la conexión (Ronda U).
    private readonly Dictionary<string, string?> _jtiPorConexion = new();

    // idUsuario -> conjunto de connectionIds activos.
    private readonly Dictionary<int, HashSet<string>> _porUsuario = new();

    // connectionId -> conjunto de nombres de grupo.
    private readonly Dictionary<string, HashSet<string>> _gruposPorConexion = new();

    public void Agregar(int idUsuario, string connectionId, string? jti = null)
    {
        lock (_cerrojo)
        {
            _porConexion[connectionId] = idUsuario;
            _jtiPorConexion[connectionId] = jti;
            if (!_porUsuario.TryGetValue(idUsuario, out var conexiones))
            {
                conexiones = new HashSet<string>();
                _porUsuario[idUsuario] = conexiones;
            }

            conexiones.Add(connectionId);
        }
    }

    public int? Quitar(string connectionId)
    {
        lock (_cerrojo)
        {
            if (!_porConexion.Remove(connectionId, out var idUsuario))
            {
                return null;
            }

            if (_porUsuario.TryGetValue(idUsuario, out var conexiones))
            {
                conexiones.Remove(connectionId);
                if (conexiones.Count == 0)
                {
                    _porUsuario.Remove(idUsuario);
                }
            }

            _gruposPorConexion.Remove(connectionId);
            _jtiPorConexion.Remove(connectionId);
            return idUsuario;
        }
    }

    public IReadOnlyCollection<string> ObtenerConnectionIds(int idUsuario)
    {
        lock (_cerrojo)
        {
            return _porUsuario.TryGetValue(idUsuario, out var conexiones)
                ? conexiones.ToArray()
                : Array.Empty<string>();
        }
    }

    public IReadOnlyCollection<string> ObtenerConnectionIdsPorJti(int idUsuario, string jti)
    {
        if (string.IsNullOrEmpty(jti))
        {
            return Array.Empty<string>();
        }

        lock (_cerrojo)
        {
            if (!_porUsuario.TryGetValue(idUsuario, out var conexiones))
            {
                return Array.Empty<string>();
            }

            return conexiones
                .Where(connectionId =>
                    _jtiPorConexion.TryGetValue(connectionId, out var conexionJti)
                    && string.Equals(conexionJti, jti, StringComparison.Ordinal))
                .ToArray();
        }
    }

    public IReadOnlyCollection<int> ObtenerUsuariosConectados()
    {
        lock (_cerrojo)
        {
            return _porUsuario.Keys.ToArray();
        }
    }

    public bool TieneConexiones(int idUsuario)
    {
        lock (_cerrojo)
        {
            return _porUsuario.TryGetValue(idUsuario, out var conexiones) && conexiones.Count > 0;
        }
    }

    public void AgregarAGrupo(string connectionId, string grupo)
    {
        lock (_cerrojo)
        {
            if (!_gruposPorConexion.TryGetValue(connectionId, out var grupos))
            {
                grupos = new HashSet<string>();
                _gruposPorConexion[connectionId] = grupos;
            }

            grupos.Add(grupo);
        }
    }

    public IReadOnlyCollection<string> ObtenerGrupos(string connectionId)
    {
        lock (_cerrojo)
        {
            return _gruposPorConexion.TryGetValue(connectionId, out var grupos)
                ? grupos.ToArray()
                : Array.Empty<string>();
        }
    }

    public void QuitarDeGrupos(string connectionId)
    {
        lock (_cerrojo)
        {
            _gruposPorConexion.Remove(connectionId);
        }
    }

    public bool UsuarioTieneConexionEnGrupo(int idUsuario, string grupo)
    {
        lock (_cerrojo)
        {
            if (!_porUsuario.TryGetValue(idUsuario, out var conexiones))
            {
                return false;
            }

            foreach (var connectionId in conexiones)
            {
                if (_gruposPorConexion.TryGetValue(connectionId, out var grupos) && grupos.Contains(grupo))
                {
                    return true;
                }
            }

            return false;
        }
    }
}