using Chess.Application.Clasificacion;

namespace Chess.Tests.Application.Clasificacion;

/// <summary>
/// Tests de la política pura Elo (Fase 16, T16.1/T16.7): sin base de datos.
/// </summary>
public class CalculoEloTests
{
    [Fact]
    public void Ratings_iguales_victoria_suma_mitad_del_factor_K()
    {
        var delta = CalculoElo.CalcularDelta(1200, 1200, ResultadoElo.Victoria);

        Assert.Equal(16, delta);
        Assert.Equal(1216, CalculoElo.CalcularNuevoRating(1200, 1200, ResultadoElo.Victoria));
    }

    [Fact]
    public void Ratings_iguales_derrota_resta_mitad_del_factor_K()
    {
        Assert.Equal(-16, CalculoElo.CalcularDelta(1200, 1200, ResultadoElo.Derrota));
        Assert.Equal(1184, CalculoElo.CalcularNuevoRating(1200, 1200, ResultadoElo.Derrota));
    }

    [Fact]
    public void Ratings_iguales_empate_no_cambia_el_rating()
    {
        Assert.Equal(0, CalculoElo.CalcularDelta(1200, 1200, ResultadoElo.Empate));
        Assert.Equal(1200, CalculoElo.CalcularNuevoRating(1200, 1200, ResultadoElo.Empate));
    }

    [Fact]
    public void El_favorito_gana_poco_y_pierde_mucho()
    {
        // 1400 vs 1000: E = 10/11 ≈ 0.909.
        Assert.Equal(3, CalculoElo.CalcularDelta(1400, 1000, ResultadoElo.Victoria));
        Assert.Equal(-29, CalculoElo.CalcularDelta(1400, 1000, ResultadoElo.Derrota));
    }

    [Fact]
    public void El_underdog_gana_mucho_y_pierde_poco()
    {
        // 1000 vs 1400: E = 1/11 ≈ 0.091.
        Assert.Equal(29, CalculoElo.CalcularDelta(1000, 1400, ResultadoElo.Victoria));
        Assert.Equal(-3, CalculoElo.CalcularDelta(1000, 1400, ResultadoElo.Derrota));
        Assert.Equal(1029, CalculoElo.CalcularNuevoRating(1000, 1400, ResultadoElo.Victoria));
    }

    [Fact]
    public void Los_deltas_de_una_partida_decisiva_son_opuestos()
    {
        var gana = CalculoElo.CalcularDelta(1200, 1200, ResultadoElo.Victoria);
        var pierde = CalculoElo.CalcularDelta(1200, 1200, ResultadoElo.Derrota);

        Assert.Equal(0, gana + pierde);
    }

    [Fact]
    public void El_nuevo_rating_respeta_el_suelo_y_el_techo()
    {
        // Con el factor K real el suelo casi nunca se alcanza, por eso se prueba
        // con límites explícitos.
        Assert.Equal(1190, CalculoElo.CalcularNuevoRating(1200, 1200, ResultadoElo.Derrota, minimo: 1190));
        Assert.Equal(1210, CalculoElo.CalcularNuevoRating(1200, 1200, ResultadoElo.Victoria, maximo: 1210));
    }

    [Fact]
    public void Invertir_es_involutivo()
    {
        Assert.Equal(ResultadoElo.Derrota, CalculoElo.Invertir(ResultadoElo.Victoria));
        Assert.Equal(ResultadoElo.Victoria, CalculoElo.Invertir(ResultadoElo.Derrota));
        Assert.Equal(ResultadoElo.Empate, CalculoElo.Invertir(ResultadoElo.Empate));
    }

    [Fact]
    public void Probabilidad_esperada_de_ratings_iguales_es_un_medio()
    {
        Assert.Equal(0.5, CalculoElo.ProbabilidadEsperada(1500, 1500), precision: 10);
    }
}
