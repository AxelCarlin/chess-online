using System.Security.Cryptography;
using Chess.Application.Abstractions;

namespace Chess.Infrastructure.Seguridad;

/// <summary>
/// Hasher real de contraseñas: PBKDF2-HMAC-SHA256 (RFC 2898) con sal aleatoria
/// de 16 bytes, 210.000 iteraciones y clave derivada de 32 bytes. NO es un hash
/// simple (SHA-256 plano) ni un hasher casero; la verificación usa comparación
/// en tiempo constante. Formato autocontenido: <c>pbkdf2-sha256$iter$sal$derivada</c>
/// (todo Base64), lo que permite subir iteraciones sin invalidar hashes viejos.
/// </summary>
public sealed class ContrasenaHasher : IContrasenaHasher
{
    public const int Iteraciones = 210_000;
    public const int TamanoSal = 16;
    public const int TamanoDerivada = 32;

    private const string Prefijo = "pbkdf2-sha256";
    private static readonly HashAlgorithmName Algoritmo = HashAlgorithmName.SHA256;
    private static readonly char[] Separador = ['$'];

    public string HashContrasena(string contrasena)
    {
        ArgumentNullException.ThrowIfNull(contrasena);

        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var derivada = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, Algoritmo, TamanoDerivada);

        return string.Join(
            Separador[0],
            Prefijo,
            Iteraciones,
            Convert.ToBase64String(sal),
            Convert.ToBase64String(derivada));
    }

    public bool VerificarContrasena(string contrasena, string hash)
    {
        ArgumentNullException.ThrowIfNull(contrasena);
        ArgumentNullException.ThrowIfNull(hash);

        // Cualquier hash corrupto (incluido el marcador del usuario sistema)
        // se rechaza sin lanzar excepciones.
        try
        {
            var partes = hash.Split(Separador, StringSplitOptions.None);
            if (partes.Length != 4 || !string.Equals(partes[0], Prefijo, StringComparison.Ordinal))
            {
                return false;
            }

            if (!int.TryParse(partes[1], out var iteraciones) || iteraciones < 1)
            {
                return false;
            }

            var sal = Convert.FromBase64String(partes[2]);
            var esperada = Convert.FromBase64String(partes[3]);
            if (sal.Length < 8 || esperada.Length < 16)
            {
                return false;
            }

            var calculada = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, iteraciones, Algoritmo, esperada.Length);
            return CryptographicOperations.FixedTimeEquals(calculada, esperada);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}