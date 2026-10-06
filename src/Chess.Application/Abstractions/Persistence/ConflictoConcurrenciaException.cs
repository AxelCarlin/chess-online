namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Excepción técnica que la capa Infrastructure traduce desde errores de
/// persistencia concurrente (p. ej. violación de unicidad de
/// <c>(IdPartida, Numero)</c>) para que el caso de uso la reconozca sin
/// depender de EF Core/Npgsql. Se materializa como
/// <c>ErrorCode.ConflictoConcurrencia</c> en el <c>Result</c>.
/// </summary>
public sealed class ConflictoConcurrenciaException : Exception
{
    public ConflictoConcurrenciaException(string message) : base(message) { }

    public ConflictoConcurrenciaException(string message, Exception innerException)
        : base(message, innerException) { }
}
