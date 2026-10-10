using Chess.Api.Realtime;

namespace Chess.Tests.Api;

/// <summary>
/// Pruebas unitarias de las piezas en memoria de la Ronda U (sin API ni BD):
/// el abortador de conexiones y el índice por sesión (jti) del registro.
/// </summary>
public class RevocacionSesionEnMemoriaTests
{
    // ---- AbortadorConexiones ----

    [Fact]
    public void Abortar_ejecuta_la_accion_una_sola_vez()
    {
        var abortador = new AbortadorConexiones();
        var ejecuciones = 0;
        abortador.Registrar("c1", () => ejecuciones++);

        Assert.True(abortador.Abortar("c1"));
        Assert.False(abortador.Abortar("c1")); // idempotente
        Assert.Equal(1, ejecuciones);
    }

    [Fact]
    public void Abortar_una_conexion_no_registrada_devuelve_falso()
    {
        var abortador = new AbortadorConexiones();

        Assert.False(abortador.Abortar("desconocida"));
    }

    [Fact]
    public void Quitar_impide_el_aborto_posterior()
    {
        var abortador = new AbortadorConexiones();
        var ejecutado = false;
        abortador.Registrar("c1", () => ejecutado = true);
        abortador.Quitar("c1");

        Assert.False(abortador.Abortar("c1"));
        Assert.False(ejecutado);
    }

    [Fact]
    public void Abortar_no_propaga_si_la_conexion_ya_estaba_cerrada()
    {
        var abortador = new AbortadorConexiones();
        abortador.Registrar("c1", () => throw new ObjectDisposedException("c1"));

        // El cierre debe ser tolerante: una conexión ya cerrada no rompe la revocación.
        Assert.True(abortador.Abortar("c1"));
    }

    // ---- RegistroConexionesActivas por jti ----

    [Fact]
    public void ObtenerConnectionIdsPorJti_filtra_por_usuario_y_sesion()
    {
        var registro = new RegistroConexionesActivas();
        registro.Agregar(1, "a1", "jti-1");
        registro.Agregar(1, "a2", "jti-2");
        registro.Agregar(2, "b1", "jti-1");

        Assert.Equal(new[] { "a1" }, registro.ObtenerConnectionIdsPorJti(1, "jti-1"));
        Assert.Equal(new[] { "a2" }, registro.ObtenerConnectionIdsPorJti(1, "jti-2"));
        // Otro usuario con el mismo jti no debe aparecer.
        Assert.Equal(new[] { "b1" }, registro.ObtenerConnectionIdsPorJti(2, "jti-1"));
        Assert.Empty(registro.ObtenerConnectionIdsPorJti(1, "jti-inexistente"));
        Assert.Empty(registro.ObtenerConnectionIdsPorJti(3, "jti-1"));
        Assert.Empty(registro.ObtenerConnectionIdsPorJti(1, string.Empty));

        // Al retirar la conexión desaparece también del índice por jti.
        registro.Quitar("a1");
        Assert.Empty(registro.ObtenerConnectionIdsPorJti(1, "jti-1"));
    }

    [Fact]
    public void Agregar_sin_jti_no_aparece_en_el_indice_por_sesion()
    {
        var registro = new RegistroConexionesActivas();
        registro.Agregar(1, "a1"); // sin jti explícito

        Assert.Equal(new[] { "a1" }, registro.ObtenerConnectionIds(1));
        Assert.Empty(registro.ObtenerConnectionIdsPorJti(1, string.Empty));
    }
}
