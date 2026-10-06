using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

/// <summary>
/// Calcula el estado del reloj para el cliente a partir de la fila de
/// RelojPartida y del último evento narrado. Regla del modelo (única fuente de
/// verdad = servidor): los tiempos restantes guardados están anclados al
/// <c>FechaEvento</c> del último <c>EventoReloj</c> y el color activo descuenta
/// tiempo desde ese ancla; el inactivo permanece congelado. Sin eventos
/// narrados, el ancla es la <c>FechaInicio</c> de la partida. El color activo
/// es siempre quien tiene el turno verdadero (toMove), salvo si la partida ya
/// terminó.
/// </summary>
internal static class EstadoReloj
{
    public static EstadoRelojDto? Calcular(
        RelojPartidaDatos? reloj,
        EventoRelojDatos? ultimoEvento,
        EstadoPartida estadoPartida,
        Color colorToMove,
        DateTime ahora,
        DateTime? fechaInicioPartida)
    {
        if (reloj is null)
        {
            return null;
        }

        var terminada = estadoPartida == EstadoPartida.Finalizada;
        DateTime anchor = ultimoEvento?.FechaEvento ?? fechaInicioPartida ?? ahora;
        var transcurrido = (int)Math.Max(0, (ahora - anchor).TotalSeconds);

        var blancoActivo = colorToMove == Color.White && !terminada;
        var negroActivo = colorToMove == Color.Black && !terminada;

        var restanteBlanco = blancoActivo ? Math.Max(0, reloj.TiempoBlanco - transcurrido) : reloj.TiempoBlanco;
        var restanteNegro = negroActivo ? Math.Max(0, reloj.TiempoNegro - transcurrido) : reloj.TiempoNegro;

        return new EstadoRelojDto(
            restanteBlanco,
            restanteNegro,
            terminada ? null : colorToMove.ToString(),
            ahora);
    }
}
