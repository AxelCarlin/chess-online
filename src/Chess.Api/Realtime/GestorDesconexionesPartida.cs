using Microsoft.Extensions.Options;

namespace Chess.Api.Realtime;

/// <summary>
/// Implementación segura para hilos en memoria de <see cref="IGestorDesconexionesPartida"/>.
/// El período de gracia se toma de las opciones tipadas <see cref="PartidaOptions"/>
/// (sección <c>Partida:GraciaDesconexionSegundos</c>), con 180 segundos por defecto
/// en código; nunca se lee IConfiguration a mano ni se hardcodea dentro de la lógica.
/// </summary>
public sealed class GestorDesconexionesPartida : IGestorDesconexionesPartida
{
    private readonly object _cerrojo = new();
    private readonly Dictionary<(int IdPartida, int IdUsuario), DesconexionPartida> _desconexiones = new();

    public int GraciaSegundosPorDefecto { get; }

    public GestorDesconexionesPartida(IOptions<PartidaOptions>? opciones = null)
    {
        var gracia = opciones?.Value.GraciaDesconexionSegundos
            ?? PartidaOptions.GraciaDesconexionSegundosPorDefecto;
        GraciaSegundosPorDefecto = gracia > 0
            ? gracia
            : PartidaOptions.GraciaDesconexionSegundosPorDefecto;
    }

    public void RegistrarDesconexion(int idPartida, int idUsuario, TimeSpan? gracia = null)
    {
        lock (_cerrojo)
        {
            var ahora = DateTime.UtcNow;
            var duracion = gracia ?? TimeSpan.FromSeconds(GraciaSegundosPorDefecto);
            var fechaLimite = ahora + duracion;

            _desconexiones[(idPartida, idUsuario)] = new DesconexionPartida(
                idPartida,
                idUsuario,
                ahora,
                fechaLimite);
        }
    }

    public bool CancelarDesconexion(int idPartida, int idUsuario)
    {
        lock (_cerrojo)
        {
            return _desconexiones.Remove((idPartida, idUsuario));
        }
    }

    public bool EstaDesconectado(int idPartida, int idUsuario)
    {
        lock (_cerrojo)
        {
            return _desconexiones.ContainsKey((idPartida, idUsuario));
        }
    }

    public DesconexionPartida? ObtenerDesconexion(int idPartida, int idUsuario)
    {
        lock (_cerrojo)
        {
            return _desconexiones.TryGetValue((idPartida, idUsuario), out var desc) ? desc : null;
        }
    }

    public IReadOnlyList<DesconexionPartida> ObtenerDesconexionesExpiradas(DateTime ahora)
    {
        lock (_cerrojo)
        {
            List<DesconexionPartida>? lista = null;
            foreach (var kvp in _desconexiones)
            {
                if (ahora >= kvp.Value.FechaLimite)
                {
                    lista ??= [];
                    lista.Add(kvp.Value);
                }
            }

            return lista ?? (IReadOnlyList<DesconexionPartida>)Array.Empty<DesconexionPartida>();
        }
    }

    public void RemoverDesconexion(int idPartida, int idUsuario)
    {
        lock (_cerrojo)
        {
            _desconexiones.Remove((idPartida, idUsuario));
        }
    }

    public void Limpiar()
    {
        lock (_cerrojo)
        {
            _desconexiones.Clear();
        }
    }
}