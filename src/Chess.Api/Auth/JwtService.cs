using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Chess.Application.Contracts;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.Auth;

/// <summary>
/// Emite JWTs firmados (HS256) con la clave de la configuración. Claims mínimos:
/// <c>sub</c> (IdUsuario), <c>email</c>, <c>name</c> y <c>jti</c> (único).
/// No incluye datos sensibles (nunca el hash de la contraseña).
/// </summary>
public sealed class JwtService
{
    private readonly JwtOptions _opciones;

    public JwtService(JwtOptions opciones) => _opciones = opciones;

    /// <summary>
    /// Token emitido más su <c>jti</c>: la capa API lo persiste como sesión
    /// (<c>SesionUsuario.Token</c>) para habilitar la revocación dirigida.
    /// </summary>
    public sealed record ResultadoToken(string Token, DateTime ExpiraEn, string Jti);

    public ResultadoToken GenerarToken(UsuarioDto usuario)
    {
        var secreto = _opciones.Secret
            ?? throw new InvalidOperationException("Jwt:Secret no está configurado.");

        var ahora = DateTime.UtcNow;
        var expiraEn = ahora.AddMinutes(_opciones.ExpirationMinutes);
        var jti = Guid.NewGuid().ToString();

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Correo),
            new Claim(JwtRegisteredClaimNames.Name, usuario.Nombre),
            new Claim(JwtRegisteredClaimNames.Jti, jti),
        };

        var token = new JwtSecurityToken(
            issuer: _opciones.Issuer,
            audience: _opciones.Audience,
            claims: claims,
            notBefore: ahora,
            expires: expiraEn,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secreto)),
                SecurityAlgorithms.HmacSha256));

        return new ResultadoToken(new JwtSecurityTokenHandler().WriteToken(token), expiraEn, jti);
    }
}