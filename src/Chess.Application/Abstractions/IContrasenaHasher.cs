namespace Chess.Application.Abstractions;

/// <summary>
/// Contrato de hashing de contraseñas. La implementación real (KDF, p. ej.
/// PBKDF2/Argon2) llegará con la infraestructura; los tests usan un fake.
/// </summary>
public interface IContrasenaHasher
{
    string HashContrasena(string contrasena);

    bool VerificarContrasena(string contrasena, string hash);
}