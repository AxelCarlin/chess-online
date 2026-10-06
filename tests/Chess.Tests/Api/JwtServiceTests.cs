using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Chess.Api.Auth;
using Chess.Application.Contracts;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Tests.Api;

public class JwtServiceTests
{
    private const string Secreto = "secreto-de-tests-ajedrez-online-2026-abcdef0123456789";

    private static JwtOptions CrearOpciones() => new()
    {
        Secret = Secreto,
        Issuer = "https://ajedrez.test",
        Audience = "ajedrez-test-clientes",
        ExpirationMinutes = 60,
    };

    /// <summary>Los mismos parámetros de validación que compone Chess.Api en Program.cs.</summary>
    private static TokenValidationParameters ParametrosValidacion(JwtOptions opciones) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = opciones.Issuer,
        ValidateAudience = true,
        ValidAudience = opciones.Audience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opciones.Secret!)),
    };

    [Fact]
    public void Generar_token_produce_jwt_firmado_con_los_claims_del_usuario()
    {
        var servicio = new JwtService(CrearOpciones());

        var resultado = servicio.GenerarToken(new UsuarioDto(15, "Ana", "ana@correo.dev"));

        Assert.False(string.IsNullOrWhiteSpace(resultado.Token));

        var principal = new JwtSecurityTokenHandler { MapInboundClaims = false }
            .ValidateToken(resultado.Token, ParametrosValidacion(CrearOpciones()), out var tokenValidado);

        Assert.NotNull(principal);
        Assert.Equal("15", principal.FindFirstValue("sub"));
        Assert.Equal("ana@correo.dev", principal.FindFirstValue("email"));
        Assert.Equal("Ana", principal.FindFirstValue("name"));

        // Vigencia igual a la configurada (60 minutos).
        var duracion = tokenValidado.ValidTo - tokenValidado.ValidFrom;
        Assert.InRange(duracion.TotalSeconds, 3598, 3602);
    }

    [Fact]
    public void Token_expirado_se_rechaza()
    {
        var opciones = CrearOpciones();
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secreto));
        var ahora = DateTime.UtcNow;
        var expirado = new JwtSecurityToken(
            issuer: opciones.Issuer,
            audience: opciones.Audience,
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, "15") },
            notBefore: ahora.AddHours(-2),
            expires: ahora.AddHours(-1),
            signingCredentials: new SigningCredentials(clave, SecurityAlgorithms.HmacSha256));
        var valor = new JwtSecurityTokenHandler().WriteToken(expirado);

        var ex = Assert.Throws<SecurityTokenExpiredException>(() =>
            new JwtSecurityTokenHandler { MapInboundClaims = false }
                .ValidateToken(valor, ParametrosValidacion(opciones), out _));

        Assert.NotNull(ex);
    }

    [Fact]
    public void Token_firmado_con_otra_clave_se_rechaza()
    {
        var servicio = new JwtService(CrearOpciones());
        var token = servicio.GenerarToken(new UsuarioDto(1, "Ana", "ana@correo.dev"));

        // Validación con un secreto distinto (emisor no confiable).
        var opcionesAjenas = CrearOpciones();
        opcionesAjenas.Secret = "otro-secreto-que-no-firma-ajedrez-online-2026-abcdef012345";

        Assert.ThrowsAny<SecurityTokenInvalidSignatureException>(() =>
            new JwtSecurityTokenHandler { MapInboundClaims = false }
                .ValidateToken(token.Token, ParametrosValidacion(opcionesAjenas), out _));
    }

    [Fact]
    public void El_token_no_incluye_datos_sensibles()
    {
        var servicio = new JwtService(CrearOpciones());

        var resultado = servicio.GenerarToken(new UsuarioDto(3, "Ana", "ana@correo.dev"));

        Assert.DoesNotContain("pbkdf2", resultado.Token, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Secreto, resultado.Token, StringComparison.OrdinalIgnoreCase);
    }
}