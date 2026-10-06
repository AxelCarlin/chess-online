namespace Chess.Domain;

/// <summary>
/// Resultado explícito de validación de una jugada. El flujo normal NO usa
/// excepciones para comprobar jugadas: se consulta <c>Game.Validate</c>.
/// </summary>
public sealed record MoveValidation(bool Valid, string Reason)
{
    public static MoveValidation Ok { get; } = new(true, string.Empty);

    public static MoveValidation Invalid(string reason) => new(false, reason);

    public bool IsValid => Valid;
}