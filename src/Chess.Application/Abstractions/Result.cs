namespace Chess.Application.Abstractions;

/// <summary>
/// Resultado explícito de un caso de uso. Nunca se lanzan excepciones para
/// errores normales de negocio: el flujo consulta <see cref="Result.IsSuccess"/>
/// o <see cref="Error"/> y la capa API decide cómo exponerlo.
/// </summary>
public abstract record Result
{
    private protected Result(bool isSuccess, ApplicationError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public ApplicationError? Error { get; }

    public static Result Success() => new ResultSinValor();

    public static Result Failure(ApplicationError error) => new ResultSinValor(error);

    public static Result<T> Success<T>(T value) => new(value);

    public static Result<T> Failure<T>(ApplicationError error) => new(error);
}

/// <summary>Caso de uso sin valor de retorno (p. ej. abandonar partida).</summary>
public sealed record ResultSinValor : Result
{
    internal ResultSinValor() : base(true, null)
    {
    }

    internal ResultSinValor(ApplicationError error) : base(false, error)
    {
    }
}

/// <summary>Caso de uso con valor de retorno. <c>Value</c> solo tiene sentido
/// cuando <see cref="Result.IsSuccess"/> es verdadero.</summary>
public sealed record Result<T> : Result
{
    public T? Value { get; }

    internal Result(T value) : base(true, null) => Value = value;

    internal Result(ApplicationError error) : base(false, error) => Value = default;

    public void Deconstruct(out T? value, out ApplicationError? error)
    {
        value = Value;
        error = Error;
    }
}