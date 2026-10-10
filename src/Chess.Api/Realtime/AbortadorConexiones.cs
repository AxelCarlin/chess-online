using System.Collections.Concurrent;

namespace Chess.Api.Realtime;

/// <summary>
/// Implementación en memoria y segura para hilos de
/// <see cref="IAbortadorConexiones"/>. Guarda el delegado de aborto que publica
/// cada conexión al conectarse; no persiste nada.
/// </summary>
public sealed class AbortadorConexiones : IAbortadorConexiones
{
    private readonly ConcurrentDictionary<string, Action> _porConexion = new(StringComparer.Ordinal);

    public void Registrar(string connectionId, Action abortar)
    {
        _porConexion[connectionId] = abortar;
    }

    public void Quitar(string connectionId)
    {
        _porConexion.TryRemove(connectionId, out _);
    }

    public bool Abortar(string connectionId)
    {
        // Se retira antes de ejecutar: abortar y desconectar son uno en uno, y
        // no queremos que una segunda llamada reejecute el delegado.
        if (!_porConexion.TryRemove(connectionId, out var abortar))
        {
            return false;
        }

        try
        {
            abortar();
        }
        catch (ObjectDisposedException)
        {
            // La conexión ya se había cerrado: el aborto es idempotente en la práctica.
        }
        catch (InvalidOperationException)
        {
            // Estado de la conexión ya terminal.
        }

        return true;
    }
}
