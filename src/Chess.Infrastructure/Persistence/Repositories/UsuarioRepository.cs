using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de usuarios sobre la tabla <c>Usuario</c>. Las consultas no
/// rastrean entidades; el inserto depende del índice único de <c>Correo</c> de
/// la base para impedir duplicados (la capa de aplicación ya lo valida).
/// </summary>
public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly ChessDbContext _db;

    public UsuarioRepository(ChessDbContext db) => _db = db;

    public async Task<UsuarioDatos?> BuscarPorCorreoAsync(string correo, CancellationToken ct = default)
    {
        // Comparación insensible a mayúsculas igual que el fake de pruebas
        // (LOWER en PostgreSQL vía Npgsql).
        var entidad = await _db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo.ToLower(), ct)
            .ConfigureAwait(false);

        return entidad is null ? null : AUsuarioDatos(entidad);
    }

    public async Task<UsuarioDatos?> BuscarPorIdAsync(int idUsuario, CancellationToken ct = default)
    {
        var entidad = await _db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == idUsuario, ct)
            .ConfigureAwait(false);

        return entidad is null ? null : AUsuarioDatos(entidad);
    }

    public Task<bool> EstaActivoAsync(int idUsuario, CancellationToken ct = default) =>
        // Un único lookup por clave primaria: la cuenta debe existir (no borrada
        // físicamente), no estar soft-deleted y estar en el estado "Activo".
        _db.Usuarios
            .AsNoTracking()
            .AnyAsync(
                u => u.Id == idUsuario
                    && u.Estatus == 1
                    && u.IdEstadoUsuario == ParametrosAplicacion.IdEstadoUsuarioActivo,
                ct);

    public Task ActualizarHashAsync(int idUsuario, string nuevoHash, CancellationToken ct = default) =>
        _db.Usuarios
            .Where(u => u.Id == idUsuario)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.ContrasenaHash, nuevoHash)
                .SetProperty(u => u.FechaModificacion, DateTime.UtcNow), ct);

    public async Task<int> AgregarAsync(UsuarioDatos usuario, CancellationToken ct = default)
    {
        var entidad = new UsuarioEntity
        {
            Nombre = usuario.Nombre,
            Correo = usuario.Correo,
            ContrasenaHash = usuario.ContrasenaHash,
            IdEstadoUsuario = usuario.IdEstadoUsuario,
            IdUsuarioCrea = usuario.IdUsuarioCrea,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
        };

        _db.Usuarios.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    private static UsuarioDatos AUsuarioDatos(UsuarioEntity e) =>
        new(e.Id, e.Nombre, e.Correo, e.ContrasenaHash, e.IdEstadoUsuario, e.IdUsuarioCrea, e.Estatus);
}