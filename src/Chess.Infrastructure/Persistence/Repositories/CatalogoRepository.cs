using Chess.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Lectura de catálogos activos para el emparejamiento. Solo consulta
/// (<c>AsNoTracking</c>) y no participa de transacciones.
///
/// <para>
/// <c>ConfiguracionPartida</c> admite duplicados: la misma combinación
/// (tiempo, incremento, modalidad) puede repetirse con distinto Id. Como el
/// cruce exige igualdad exacta de Id, el catálogo devuelve un representante
/// canónico por combinación — el de menor Id — para que el cliente ofrezca una
/// sola opción por modalidad de juego y el cruce sea determinista.
/// </para>
/// </summary>
public sealed class CatalogoRepository : ICatalogoRepository
{
    private readonly ChessDbContext _db;

    public CatalogoRepository(ChessDbContext db) => _db = db;

    public async Task<CatalogosMatchmakingDatos> ObtenerCatalogosMatchmakingAsync(CancellationToken ct = default)
    {
        var tipos = await _db.TiposPartida
            .AsNoTracking()
            .Where(t => t.Estatus == 1)
            .OrderBy(t => t.Id)
            .Select(t => new OpcionCatalogoDatos(t.Id, t.Descripcion))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var modalidades = await _db.ModalidadesPartida
            .AsNoTracking()
            .Where(m => m.Estatus == 1)
            .OrderBy(m => m.Id)
            .Select(m => new OpcionCatalogoDatos(m.Id, m.Descripcion))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Descripción de la modalidad de tiempo: se resuelve aparte para no
        // depender de la traducción de un GroupBy con navegación.
        var modalidadesTiempo = await _db.ModalidadesTiempo
            .AsNoTracking()
            .Where(m => m.Estatus == 1)
            .ToDictionaryAsync(m => m.Id, m => m.Descripcion, ct)
            .ConfigureAwait(false);

        // ConfiguracionPartida admite duplicados con distinto Id; el cruce exige
        // igualdad de Id, así que se devuelve un representante canónico por
        // combinación (el de menor Id) para que el cliente ofrezca una sola opción.
        var grupos = await _db.ConfiguracionesPartida
            .AsNoTracking()
            .Where(c => c.Estatus == 1)
            .GroupBy(c => new { c.TiempoInicial, c.Incremento, c.IdModalidadTiempo })
            .Select(g => new
            {
                Id = g.Min(c => c.Id),
                g.Key.TiempoInicial,
                g.Key.Incremento,
                g.Key.IdModalidadTiempo,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var configuraciones = grupos
            .OrderBy(c => c.TiempoInicial)
            .ThenBy(c => c.Incremento)
            .ThenBy(c => c.IdModalidadTiempo)
            .Select(c => new ConfiguracionCatalogoDatos(
                c.Id,
                c.TiempoInicial,
                c.Incremento,
                c.IdModalidadTiempo,
                modalidadesTiempo.TryGetValue(c.IdModalidadTiempo, out var descripcion) ? descripcion : string.Empty))
            .ToList();

        return new CatalogosMatchmakingDatos(tipos, modalidades, configuraciones);
    }
}
