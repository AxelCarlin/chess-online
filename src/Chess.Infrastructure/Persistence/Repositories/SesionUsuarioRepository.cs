using Chess.Application.Abstractions.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de sesiones sobre la tabla existente <c>SesionUsuario</c>. La
/// columna <c>Token</c> almacena el <c>jti</c> del JWT (nunca el token completo),
/// de modo que la base no contiene credenciales usables. La comprobación de
/// sesión (camino caliente de cada petición autenticada) se apoya en el índice
/// único de <c>Token</c>.
/// </summary>
public sealed class SesionUsuarioRepository : ISesionUsuarioRepository
{
    private readonly ChessDbContext _db;

    public SesionUsuarioRepository(ChessDbContext db) => _db = db;

    public async Task AgregarAsync(SesionUsuarioDatos sesion, CancellationToken ct = default)
    {
        _db.SesionesUsuario.Add(new SesionUsuarioEntity
        {
            Token = sesion.Token,
            FechaInicio = sesion.FechaInicio,
            FechaExpiracion = sesion.FechaExpiracion,
            DireccionIp = sesion.DireccionIp,
            AgenteUsuario = sesion.AgenteUsuario,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            // La sesión la firma el propio usuario: satisface ambas FK a Usuario.
            IdUsuarioCrea = sesion.IdUsuario,
            IdUsuario = sesion.IdUsuario,
        });

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public Task<bool> SesionActivaAsync(string jti, int idUsuario, CancellationToken ct = default)
    {
        var ahora = DateTime.UtcNow;
        return _db.SesionesUsuario
            .AsNoTracking()
            .AnyAsync(
                s => s.Token == jti
                    && s.IdUsuario == idUsuario
                    && s.Estatus == 1
                    && s.FechaExpiracion > ahora,
                ct);
    }

    public Task<int> CerrarPorJtiAsync(string jti, int idUsuario, CancellationToken ct = default) =>
        _db.SesionesUsuario
            .Where(s => s.Token == jti && s.IdUsuario == idUsuario && s.Estatus == 1)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Estatus, (short)0)
                .SetProperty(x => x.FechaModificacion, DateTime.UtcNow), ct);

    public Task<int> CerrarTodasAsync(int idUsuario, CancellationToken ct = default) =>
        _db.SesionesUsuario
            .Where(s => s.IdUsuario == idUsuario && s.Estatus == 1)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Estatus, (short)0)
                .SetProperty(x => x.FechaModificacion, DateTime.UtcNow), ct);

    public Task<int> LimpiarExpiradasAsync(int idUsuario, DateTime ahora, CancellationToken ct = default) =>
        _db.SesionesUsuario
            .Where(s => s.IdUsuario == idUsuario && s.FechaExpiracion <= ahora)
            .ExecuteDeleteAsync(ct);
}
