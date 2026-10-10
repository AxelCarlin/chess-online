using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

/// <summary>
/// Catálogos para construir una solicitud de emparejamiento sin cablear Ids en
/// el cliente. Solo consulta y no depende de la identidad.
/// </summary>
public sealed class ConsultarCatalogosMatchmaking
{
    private readonly ICatalogoRepository _catalogos;

    public ConsultarCatalogosMatchmaking(ICatalogoRepository catalogos) => _catalogos = catalogos;

    public async Task<Result<CatalogosMatchmakingDto>> EjecutarAsync(CancellationToken ct = default)
    {
        var datos = await _catalogos.ObtenerCatalogosMatchmakingAsync(ct).ConfigureAwait(false);

        return Result.Success(new CatalogosMatchmakingDto(
            datos.TiposPartida
                .Select(o => new OpcionCatalogoDto(o.Id, o.Descripcion)).ToList(),
            datos.ModalidadesPartida
                .Select(o => new OpcionCatalogoDto(o.Id, o.Descripcion)).ToList(),
            datos.Configuraciones
                .Select(c => new ConfiguracionPartidaOpcionDto(
                    c.Id, c.TiempoInicial, c.Incremento, c.IdModalidadTiempo, c.ModalidadTiempo))
                .ToList()));
    }
}
