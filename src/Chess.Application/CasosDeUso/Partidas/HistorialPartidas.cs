using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record HistorialPartidasQuery(int Page = 1, int PageSize = 20);

/// <summary>Historial paginado de partidas terminadas del usuario autenticado.</summary>
public sealed class HistorialPartidas
{
    private const int PageSizeDefault = 20;
    private const int PageSizeMaximo = 100;

    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ICurrentUser _usuarioActual;

    public HistorialPartidas(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ICurrentUser usuarioActual)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<Paginado<PartidaResumenDto>>> EjecutarAsync(
        HistorialPartidasQuery query,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<Paginado<PartidaResumenDto>>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Se requiere autenticación para consultar el historial."));
        }

        var page = query.Page <= 0 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? PageSizeDefault : query.PageSize;
        if (pageSize > PageSizeMaximo)
        {
            pageSize = PageSizeMaximo;
        }

        var (items, total) = await _partidas.ObtenerParticipacionesTerminadasPaginadasAsync(
            idUsuario.Value,
            page,
            pageSize,
            ct).ConfigureAwait(false);

        var resumenes = new List<PartidaResumenDto>(items.Count);
        foreach (var item in items)
        {
            var movimientos = await _movimientos.ObtenerPorIdPartidaAsync(item.Partida.Id, ct).ConfigureAwait(false);
            resumenes.Add(new PartidaResumenDto(
                item.Partida.Id,
                item.Partida.Codigo,
                item.Partida.Estado,
                item.Partida.Resultado,
                item.Partida.FechaInicio,
                item.Partida.FechaFin,
                item.Color));
        }

        return Result.Success(new Paginado<PartidaResumenDto>(
            resumenes,
            total,
            page,
            pageSize));
    }
}
