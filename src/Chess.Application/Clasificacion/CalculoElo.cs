namespace Chess.Application.Clasificacion;

/// <summary>Resultado de una partida desde la perspectiva de un jugador.</summary>
public enum ResultadoElo
{
    /// <summary>El jugador ganó.</summary>
    Victoria = 1,

    /// <summary>La partida terminó en tablas.</summary>
    Empate = 0,

    /// <summary>El jugador perdió.</summary>
    Derrota = -1,
}

/// <summary>
/// Política pura del sistema de clasificación Elo. No toca persistencia: recibe
/// ratings y un resultado y devuelve el delta o el nuevo rating. Es testeable sin
/// base de datos (Fase 16, T16.1).
/// </summary>
public static class CalculoElo
{
    /// <summary>Rating inicial de todo jugador sin clasificación previa (D3).</summary>
    public const int RatingInicial = 1200;

    /// <summary>Suelo de rating: nunca se desciende por debajo (D3).</summary>
    public const int RatingMinimo = 100;

    /// <summary>Techo de rating configurable.</summary>
    public const int RatingMaximo = 3000;

    /// <summary>Factor K fijo (D3).</summary>
    public const int K = 32;

    /// <summary>
    /// Probabilidad esperada de victoria del jugador frente al rival según la
    /// fórmula logística estándar <c>E = 1 / (1 + 10^((Rr - R)/400))</c>.
    /// </summary>
    public static double ProbabilidadEsperada(int ratingJugador, int ratingRival) =>
        1.0 / (1.0 + Math.Pow(10.0, (ratingRival - ratingJugador) / 400.0));

    /// <summary>
    /// Delta de rating del jugador tras la partida. Positivo si rinde por encima
    /// de lo esperado, negativo si rinde por debajo.
    /// </summary>
    public static int CalcularDelta(int ratingJugador, int ratingRival, ResultadoElo resultado)
    {
        var puntuacion = resultado switch
        {
            ResultadoElo.Victoria => 1.0,
            ResultadoElo.Empate => 0.5,
            _ => 0.0,
        };

        var delta = K * (puntuacion - ProbabilidadEsperada(ratingJugador, ratingRival));
        return (int)Math.Round(delta, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Nuevo rating tras aplicar el delta, acotado al rango
    /// [<paramref name="minimo"/>, <paramref name="maximo"/>].
    /// </summary>
    public static int CalcularNuevoRating(
        int ratingJugador,
        int ratingRival,
        ResultadoElo resultado,
        int minimo = RatingMinimo,
        int maximo = RatingMaximo)
    {
        var nuevo = ratingJugador + CalcularDelta(ratingJugador, ratingRival, resultado);
        return Math.Clamp(nuevo, minimo, maximo);
    }

    /// <summary>Resultado del rival (inverso del resultado desde la otra perspectiva).</summary>
    public static ResultadoElo Invertir(ResultadoElo resultado) => resultado switch
    {
        ResultadoElo.Victoria => ResultadoElo.Derrota,
        ResultadoElo.Derrota => ResultadoElo.Victoria,
        _ => ResultadoElo.Empate,
    };
}
