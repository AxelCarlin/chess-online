using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Contracts;

public sealed record PartidaDetalleDto(
    int IdPartida,
    string Codigo,
    EstadoPartida Estado,
    ResultadoPartida? Resultado,
    MotivoFinalizacionPartida? MotivoFinalizacion,
    DateTime? FechaInicio,
    DateTime? FechaFin,
    Color ColorDelUsuario,
    int CantidadMovimientos,
    int? TiempoInicial,
    int? Incremento,
    int? IdModalidadTiempo,
    string? FenInicial,
    string? FenFinal);

public sealed record MovimientoReplayDto(
    int Numero,
    string Notacion,
    string Fen,
    DateTime FechaMovimiento,
    int IdUsuario,
    Color Color,
    TipoMovimiento TipoMovimiento,
    string CasillaOrigen,
    string CasillaDestino,
    PieceType? Promocion);

public sealed record ReplayPartidaDto(
    int IdPartida,
    string Codigo,
    EstadoPartida Estado,
    ResultadoPartida? Resultado,
    MotivoFinalizacionPartida? MotivoFinalizacion,
    DateTime? FechaInicio,
    DateTime? FechaFin,
    Color ColorDelUsuario,
    int CantidadMovimientos,
    string FenInicial,
    IReadOnlyList<MovimientoReplayDto> Movimientos,
    string? FenFinal);
