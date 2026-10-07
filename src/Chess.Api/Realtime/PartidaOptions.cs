namespace Chess.Api.Realtime;

/// <summary>
/// Opciones de partida en tiempo real (sección <c>Partida</c> de configuración).
/// Fase 14: el período de gracia de desconexión se configura aquí y nunca se
/// hardcodea dentro de la lógica; el valor por defecto en código es 180 segundos
/// (los entornos pueden sobrescribirlo con <c>Partida:GraciaDesconexionSegundos</c>).
/// </summary>
public sealed class PartidaOptions
{
    /// <summary>Sección de configuración donde viven estas opciones.</summary>
    public const string Seccion = "Partida";

    /// <summary>Período de gracia por defecto tras la desconexión (segundos).</summary>
    public const int GraciaDesconexionSegundosPorDefecto = 180;

    /// <summary>
    /// Segundos que un participante tiene para reconectar antes de que la
    /// partida se finalice por desconexión.
    /// </summary>
    public int GraciaDesconexionSegundos { get; set; } = GraciaDesconexionSegundosPorDefecto;
}