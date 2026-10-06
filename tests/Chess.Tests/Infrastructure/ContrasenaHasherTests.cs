using Chess.Infrastructure.Seguridad;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Pruebas del hasher real de contraseñas (PBKDF2): formato autocontenido,
/// sal aleatoria, verificación correcta, rechazo de contraseñas incorrectas y
/// manejo seguro de hashes corruptos/ajenos.
/// </summary>
public class ContrasenaHasherTests
{
    private readonly ContrasenaHasher _hasher = new();

    [Fact]
    public void Hash_es_verificable_con_la_misma_contrasena()
    {
        var hash = _hasher.HashContrasena("Clave-secreta-123");
        Assert.True(_hasher.VerificarContrasena("Clave-secreta-123", hash));
    }

    [Fact]
    public void Constrasena_incorrecta_se_rechaza()
    {
        var hash = _hasher.HashContrasena("correcta");
        Assert.False(_hasher.VerificarContrasena("incorrecta", hash));
    }

    [Fact]
    public void Dos_hashes_de_la_misma_contrasena_difieren_por_sal_aleatoria()
    {
        var primero = _hasher.HashContrasena("misma-clave");
        var segundo = _hasher.HashContrasena("misma-clave");

        Assert.NotEqual(primero, segundo);
        Assert.True(_hasher.VerificarContrasena("misma-clave", primero));
        Assert.True(_hasher.VerificarContrasena("misma-clave", segundo));
    }

    [Fact]
    public void Hash_es_autocontenido_con_iteraciones_leyendo_el_prefijo_y_sal()
    {
        var hash = _hasher.HashContrasena("clave");
        var partes = hash.Split('$');

        Assert.Equal(4, partes.Length);
        Assert.Equal("pbkdf2-sha256", partes[0]);
        Assert.Equal(ContrasenaHasher.Iteraciones.ToString(), partes[1]);
        Assert.False(string.IsNullOrWhiteSpace(partes[2]));
        Assert.False(string.IsNullOrWhiteSpace(partes[3]));
    }

    [Fact]
    public void Hash_corrupto_o_marcador_ajeno_se_rechaza_sin_lanzar()
    {
        // El usuario sistema tiene este marcador sembrado; no debe parsearse
        // como un hash válido ni lanzar excepción.
        Assert.False(_hasher.VerificarContrasena("x", "marcador-no-login-sistema"));
        Assert.False(_hasher.VerificarContrasena("x", ""));
        Assert.False(_hasher.VerificarContrasena("x", "pbkdf2-sha256$abc$no-sale$no-sale"));
        Assert.False(_hasher.VerificarContrasena("x", "pbkdf2-sha256$0$aGkgbXVuZG8=$aG9sYQ=="));
    }
}