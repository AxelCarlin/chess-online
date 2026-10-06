using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Realtime;

/// <summary>
/// Validación mínima para asociar una conexión autenticada a un grupo de
/// partida: el usuario debe ser participante de esa partida. La autorización
/// completa de pertenencia (movimientos, tablero, etc.) se resolverá al
/// implementar la partida en tiempo real.
/// </summary>
public interface IParticipacionEnPartida
{
    Task<bool> UsuarioParticipaAsync(int idUsuario, int idPartida, CancellationToken ct = default);
}

/// <summary>Comprueba la participación en la tabla <c>ParticipantePartida</c>.</summary>
public sealed class ParticipacionEnPartida : IParticipacionEnPartida
{
    private readonly ChessDbContext _db;

    public ParticipacionEnPartida(ChessDbContext db) => _db = db;

    public Task<bool> UsuarioParticipaAsync(int idUsuario, int idPartida, CancellationToken ct = default) =>
        _db.ParticipantesPartida.AnyAsync(
            p => p.IdPartida == idPartida && p.IdUsuario == idUsuario,
            ct);
}