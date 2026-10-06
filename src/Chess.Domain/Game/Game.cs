namespace Chess.Domain;

/// <summary>
/// Partida: posición + acceso a las reglas. Es el punto de entrada del
/// motor. Inmutable: cada jugada legal produce una nueva partida.
/// </summary>
public sealed class Game
{
    public Position Position { get; }

    private Game(Position position) => Position = position;

    public static Game Initial() => FromFen(Fen.Initial);

    public static Game FromFen(string fen) => new(Fen.Parse(fen));

    public IReadOnlyList<Move> GenerateLegalMoves() => MoveGenerator.GenerateLegalMoves(Position);

    public bool IsCheck => MoveGenerator.IsInCheck(Position, Position.ToMove);

    public GameStatus Status
    {
        get
        {
            if (GenerateLegalMoves().Count > 0)
                return GameStatus.InProgress;
            return IsCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
        }
    }

    public GameOutcome Outcome => Status switch
    {
        GameStatus.Checkmate =>
            Position.ToMove == Color.White ? GameOutcome.BlackWins : GameOutcome.WhiteWins,
        GameStatus.Stalemate => GameOutcome.Draw,
        _ => GameOutcome.InProgress,
    };

    public Color? Winner => Status == GameStatus.Checkmate ? Position.ToMove.Opponent() : null;

    public bool IsTerminated => Status != GameStatus.InProgress;

    /// <summary>
    /// Valida una jugada con un resultado explícito. No lanza excepciones:
    /// es el flujo normal para comprobar jugadas.
    /// </summary>
    public MoveValidation Validate(Move move) => MoveValidator.Validate(Position, move);

    public bool IsLegal(Move move) => Validate(move).Valid;

    /// <summary>
    /// Intenta aplicar una jugada sin lanzar excepciones. Cuando es válida,
    /// <paramref name="next"/> contiene la partida resultante.
    /// </summary>
    public bool TryMakeMove(Move move, out Game? next)
    {
        var validation = Validate(move);
        next = validation.Valid ? new Game(Position.Apply(move)) : null;
        return validation.Valid;
    }

    /// <summary>
    /// Aplica una jugada ya validada por el motor. Lanza únicamente cuando
    /// se usa mal (jugada inválida), no como flujo normal.
    /// </summary>
    public Game MakeMove(Move move)
    {
        var validation = Validate(move);
        if (!validation.Valid)
            throw new ArgumentException($"Movimiento inválido: {validation.Reason}", nameof(move));
        return new Game(Position.Apply(move));
    }

    public string ToFen() => Fen.ToFen(Position);
}