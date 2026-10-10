namespace Chess.Api.Realtime;

/// <summary>
/// Estado en memoria de las conexiones SignalR activas del proceso: un usuario
/// puede tener varias conexiones simultáneas y cada conexión puede pertenecer a
/// varios grupos de partida. Nada de este estado se persiste en PostgreSQL:
/// es exclusivo del proceso actual (el escalado horizontal añadirá un backplane
/// en una fase posterior).
/// </summary>
public interface IRegistroConexionesActivas
{
    /// <summary>
    /// Registra una conexión para un usuario autenticado. <paramref name="jti"/>
    /// es el identificador de la sesión (claim jti del JWT) que abrió la
    /// conexión; permite cerrar solo las conexiones de una sesión concreta
    /// (Ronda U). Puede ser nulo si el token no lo aportara.
    /// </summary>
    void Agregar(int idUsuario, string connectionId, string? jti = null);

    /// <summary>
    /// Retira una conexión (y sus grupos). Devuelve el id del usuario al que
    /// pertenecía, o <c>null</c> si no estaba registrada.
    /// </summary>
    int? Quitar(string connectionId);

    /// <summary>Connection ids activos de un usuario (puede ser vacío).</summary>
    IReadOnlyCollection<string> ObtenerConnectionIds(int idUsuario);

    /// <summary>
    /// Connection ids activos de un usuario asociados a una sesión (jti)
    /// concreta. Base del cierre selectivo en el "logout" de un solo
    /// dispositivo (Ronda U).
    /// </summary>
    IReadOnlyCollection<string> ObtenerConnectionIdsPorJti(int idUsuario, string jti);

    /// <summary>Usuarios con al menos una conexión activa.</summary>
    IReadOnlyCollection<int> ObtenerUsuariosConectados();

    /// <summary>Si el usuario tiene alguna conexión activa.</summary>
    bool TieneConexiones(int idUsuario);

    /// <summary>Asocia una conexión a un nombre de grupo (memoria del proceso).</summary>
    void AgregarAGrupo(string connectionId, string grupo);

    /// <summary>Grupos registrados para una conexión (el hub los abandona al desconectar).</summary>
    IReadOnlyCollection<string> ObtenerGrupos(string connectionId);

    /// <summary>Olvida todos los grupos de una conexión.</summary>
    void QuitarDeGrupos(string connectionId);

    /// <summary>
    /// Devuelve verdadero si el usuario mantiene al menos una conexión activa
    /// asignada al grupo especificado (p. ej. otra pestaña o dispositivo en la partida).
    /// </summary>
    bool UsuarioTieneConexionEnGrupo(int idUsuario, string grupo);
}