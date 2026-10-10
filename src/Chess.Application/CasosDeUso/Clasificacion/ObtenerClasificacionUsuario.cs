using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Clasificacion;

/// <summary>Caso de uso para obtener la clasificación Elo de un usuario.</summary>
public sealed class ObtenerClasificacionUsuario
{
    private readonly IClasificacionRepository _clasificacionRepo;

    public ObtenerClasificacionUsuario(IClasificacionRepository clasificacionRepo)
    {
        _clasificacionRepo = clasificacionRepo;
    }

    public async Task<Result<ClasificacionUsuarioDatos>> EjecutarAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        var clasificacion = await _clasificacionRepo.ObtenerPorIdAsync(idUsuario, ct: ct);

        if (clasificacion is null)
        {
            return Result.Failure<ClasificacionUsuarioDatos>(new(
                ErrorCode.ClasificacionNoEncontrada,
                "El usuario no tiene clasificación registrada."));
        }

        return Result.Success(clasificacion);
    }
}
