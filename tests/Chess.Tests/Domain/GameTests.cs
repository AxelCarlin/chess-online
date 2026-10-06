using Chess.Domain;

namespace Chess.Tests.Domain;

/// <summary>
/// Estado de partida, finales, enroque, captura al paso, promoción y FEN.
/// </summary>
public class GameTests
{
    private static Game New(string fen) => Game.FromFen(fen);

    // ── Posición inicial ───────────────────────────────────────────────────

    [Fact]
    public void Posicion_Inicial_FEN()
        => Assert.Equal(Fen.Initial, Game.Initial().ToFen());

    [Fact]
    public void Posicion_Inicial_Tiene_20_Movimientos_Legales()
    {
        var moves = Game.Initial().GenerateLegalMoves();
        Assert.Equal(20, moves.Count);
        Assert.All(moves, m => Assert.Equal(Color.White, m.Piece.Color));
    }

    // ── FEN ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1")]
    [InlineData("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3")]
    [InlineData("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1")]
    [InlineData("8/8/4k3/5p2/4K3/8/8/8 w - - 0 1")]
    public void FEN_RoundTrip_Conserva_La_Posicion(string fen)
        => Assert.Equal(fen, Fen.ToFen(Fen.Parse(fen)));

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR")]
    [InlineData("8/8/8/8/8/8/8/9 w - - 0 1")]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR x - - 0 1")]
    public void FEN_Parser_Rechaza_FEN_Invalidos(string fen)
        => Assert.Throws<FormatException>(() => Fen.Parse(fen));

    [Fact]
    public void Secuencia_De_Jugadas_Actualiza_El_FEN()
    {
        var game = Game.Initial();
        game = game.MakeMove(game.GenerateLegalMoves().Single(m => m.ToUci() == "e2e4"));
        Assert.Equal(Color.Black, game.Position.ToMove);
        game = game.MakeMove(game.GenerateLegalMoves().Single(m => m.ToUci() == "e7e5"));
        Assert.Equal(Color.White, game.Position.ToMove);
        Assert.Equal(2, game.Position.FullmoveNumber);
        Assert.Equal(0, game.Position.HalfmoveClock);
        Assert.Equal("rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2", game.ToFen());
    }

    // ── Jaque, jaque mate, ahogado ─────────────────────────────────────────

    [Fact]
    public void Jaque_Es_Detectado()
    {
        var game = New("4k2R/8/8/8/8/8/8/4K3 b - - 0 1"); // torre blanca h8
        Assert.True(game.IsCheck);
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.True(game.GenerateLegalMoves().Count > 0);
        Assert.False(game.IsTerminated);
    }

    [Fact]
    public void JaqueMate_FoolsMate()
    {
        var game = New("rnbqkbnr/ppp1pppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 0 2");
        Assert.True(game.IsCheck);
        Assert.Equal(GameStatus.Checkmate, game.Status);
        Assert.Equal(GameOutcome.BlackWins, game.Outcome);
        Assert.Equal(Color.Black, game.Winner);
        Assert.Empty(game.GenerateLegalMoves());
        Assert.True(game.IsTerminated);
    }

    [Fact]
    public void Ahogado_Es_Detectado()
    {
        var game = New("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        Assert.False(game.IsCheck);
        Assert.Equal(GameStatus.Stalemate, game.Status);
        Assert.Equal(GameOutcome.Draw, game.Outcome);
        Assert.Null(game.Winner);
        Assert.Empty(game.GenerateLegalMoves());
        Assert.True(game.IsTerminated);
    }

    // ── Enroque ────────────────────────────────────────────────────────────

    [Fact]
    public void Enroque_Corto_Mueve_Rey_Y_Torre()
    {
        var game = New("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var castle = game.GenerateLegalMoves().Single(m => m.From.Name == "e1" && m.To.Name == "g1" && m.Castling == CastlingSide.KingSide);
        var after = game.MakeMove(castle);
        Assert.Equal(new Piece(PieceType.King, Color.White), after.Position.Board.Get(Square.Parse("g1")));
        Assert.Equal(new Piece(PieceType.Rook, Color.White), after.Position.Board.Get(Square.Parse("f1")));
        Assert.Null(after.Position.Board.Get(Square.Parse("e1")));
        Assert.Null(after.Position.Board.Get(Square.Parse("h1")));
        Assert.Equal("r3k2r/8/8/8/8/8/8/R4RK1 b kq - 1 1", after.ToFen());
    }

    [Fact]
    public void Enroque_Largo_Mueve_Rey_Y_Torre()
    {
        var game = New("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var castle = game.GenerateLegalMoves().Single(m => m.From.Name == "e1" && m.To.Name == "c1" && m.Castling == CastlingSide.QueenSide);
        var after = game.MakeMove(castle);
        Assert.Equal(new Piece(PieceType.King, Color.White), after.Position.Board.Get(Square.Parse("c1")));
        Assert.Equal(new Piece(PieceType.Rook, Color.White), after.Position.Board.Get(Square.Parse("d1")));
        Assert.Null(after.Position.Board.Get(Square.Parse("a1")));
        Assert.Equal("r3k2r/8/8/8/8/8/8/2KR3R b kq - 1 1", after.ToFen());
    }

    [Fact]
    public void Enroque_Ilegal_Cuando_El_Rey_Esta_En_Jaque()
    {
        var game = New("r3k2r/8/8/8/8/8/4r3/R3K2R w KQkq - 0 1"); // torre negra e2
        Assert.True(game.IsCheck);
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.Castling is not null);
        var validation = game.Validate(MoveTo(game, "e1", "g1", castling: CastlingSide.KingSide));
        Assert.False(validation.Valid);
        Assert.Contains("jaque", validation.Reason);
    }

    [Fact]
    public void Enroque_Ilegal_Si_El_Rey_Atraviesa_Una_Casilla_Atacada()
    {
        // Torre negra f8 ataca f1: el enroque corto cruzaría f1 atacada.
        var game = New("5r2/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.KingSide);
        Assert.Contains(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.QueenSide);
        var validation = game.Validate(MoveTo(game, "e1", "g1", castling: CastlingSide.KingSide));
        Assert.False(validation.Valid);
        Assert.Contains("atravesaría", validation.Reason);
    }

    [Fact]
    public void Enroque_Largo_Ilegal_Si_El_Rey_Atraviesa_Una_Casilla_Atacada()
    {
        // Torre negra d8 ataca d1: el enroque largo cruzaría d1 atacada.
        var game = New("3r4/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.QueenSide);
        Assert.Contains(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.KingSide);
        var validation = game.Validate(MoveTo(game, "e1", "c1", castling: CastlingSide.QueenSide));
        Assert.False(validation.Valid);
        Assert.Contains("atravesaría", validation.Reason);
    }

    [Fact]
    public void Enroque_Largo_Es_Valido_Aunque_b1_Este_Atacada()
    {
        // Torre negra b8 ataca b1; la casilla b no se recorre ni se pisa con el rey.
        var game = New("1r6/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        Assert.Contains(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.QueenSide);
        Assert.Contains(game.GenerateLegalMoves(), m => m.Castling == CastlingSide.KingSide);
    }

    [Fact]
    public void Enroque_Rechazado_Sin_Torre_En_La_Esquina()
    {
        var game = New("4k3/8/8/8/8/8/8/4K3 w KQkq - 0 1"); // derechos fantasma
        var validation = game.Validate(MoveTo(game, "e1", "g1", castling: CastlingSide.KingSide));
        Assert.False(validation.Valid);
        Assert.Contains("torre", validation.Reason);
    }

    // ── Captura al paso ─────────────────────────────────────────────────────

    [Fact]
    public void Captura_Al_Paso_Legal()
    {
        var game = New("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        var epMove = game.GenerateLegalMoves().Single(m => m.From.Name == "e5" && m.To.Name == "f6" && m.IsEnPassant);
        Assert.Equal(Color.Black, epMove.Captured!.Color);
        var after = game.MakeMove(epMove);
        Assert.Equal(new Piece(PieceType.Pawn, Color.White), after.Position.Board.Get(Square.Parse("f6")));
        Assert.Null(after.Position.Board.Get(Square.Parse("f5")));
        Assert.Null(after.Position.EnPassantTarget);
    }

    [Fact]
    public void Captura_Al_Paso_No_Disponible_Tras_Otra_Jugada()
    {
        var game = New("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        var after = game.MakeMove(game.GenerateLegalMoves().Single(m => m.From.Name == "e5" && m.To.Name == "e6"));
        Assert.Null(after.Position.EnPassantTarget);
    }

    [Fact]
    public void Captura_Al_Paso_Expone_El_Rey_Y_Es_Ilegal()
    {
        // Caso clásico: d5xc6 al paso retira el peón c5 y la torre a5 ataca e5.
        var game = New("8/8/8/r1pPK3/8/8/8/8 w - c6 0 1");
        Assert.False(IsLegal(game, "d5", "c6", enPassant: true));
        Assert.True(IsLegal(game, "d5", "d6"));
    }

    // ── Promoción ──────────────────────────────────────────────────────────

    [Fact]
    public void Promocion_Genera_Una_Jugada_Por_Pieza()
    {
        var game = New("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1");
        var promotions = game.GenerateLegalMoves()
            .Where(m => m.From.Name == "d7" && m.To.Name == "d8")
            .ToList();
        Assert.Equal(4, promotions.Count);
        var expected = new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight }.OrderBy(p => p);
        Assert.Equal(expected, promotions.Select(m => m.Promotion!.Value).OrderBy(p => p));

        var queen = game.MakeMove(promotions.Single(m => m.Promotion == PieceType.Queen));
        Assert.Equal(new Piece(PieceType.Queen, Color.White), queen.Position.Board.Get(Square.Parse("d8")));
        Assert.Equal("3Qk3/8/8/8/8/8/8/4K3 b - - 0 1", queen.ToFen());
    }

    [Fact]
    public void Promocion_Con_Captura()
    {
        // Peón d7 captura la torre negra en c8 y promueve.
        var game = New("2r5/3P4/4k3/8/8/8/8/4K3 w - - 0 1");
        var capture = game.GenerateLegalMoves().Single(m => m.From.Name == "d7" && m.To.Name == "c8" && m.Promotion == PieceType.Queen);
        Assert.Equal(PieceType.Rook, capture.Captured!.Type);
        var after = game.MakeMove(capture);
        Assert.Equal(new Piece(PieceType.Queen, Color.White), after.Position.Board.Get(Square.Parse("c8")));
        Assert.Null(after.Position.Board.Get(Square.Parse("d7")));
    }

    // ── Derechos de enroque y determinismo ──────────────────────────────────

    [Fact]
    public void Enroque_Derechos_Se_Pierden_Al_Mover_La_Torre()
    {
        var game = New("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var after = game.MakeMove(game.GenerateLegalMoves().Single(m => m.From.Name == "h1" && m.To.Name == "h3"));
        Assert.Equal("r3k2r/8/8/8/8/7R/8/R3K3 b Qkq - 1 1", after.ToFen());
    }

    [Fact]
    public void Enroque_Derechos_Se_Pierden_Al_Capturar_Una_Torre()
    {
        var game = New("r3k3/8/8/8/8/8/8/R3K3 w Qkq - 0 1");
        var after = game.MakeMove(game.GenerateLegalMoves().Single(m => m.From.Name == "a1" && m.To.Name == "a8"));
        Assert.Equal("R3k3/8/8/8/8/8/8/4K3 b k - 0 1", after.ToFen());
    }

    [Fact]
    public void Generacion_De_Jugadas_Es_Determinista()
    {
        var game = New("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var first = game.GenerateLegalMoves().Select(m => m.ToUci()).ToList();
        var second = game.GenerateLegalMoves().Select(m => m.ToUci()).ToList();
        Assert.Equal(first, second);
    }

    // ── Aplicación de jugadas (flujo normal sin excepciones) ───────────────

    [Fact]
    public void TryMakeMove_No_Lanza_Y_Devuelve_Resultado_Explicito()
    {
        var game = New(Fen.Initial);
        Assert.False(game.TryMakeMove(MoveTo(game, "e7", "e5"), out var next));
        Assert.Null(next);

        Assert.True(game.TryMakeMove(MoveTo(game, "e2", "e4"), out var valid));
        Assert.NotNull(valid);
        Assert.Equal(Color.Black, valid!.Position.ToMove);
    }

    [Fact]
    public void MakeMove_Lanza_Solo_Por_Uso_Incorrecto()
    {
        var game = New(Fen.Initial);
        Assert.Throws<ArgumentException>(() => game.MakeMove(MoveTo(game, "e7", "e5")));
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static Move MoveTo(Game game, string from, string to, PieceType? promotion = null, CastlingSide? castling = null, bool enPassant = false)
    {
        var piece = game.Position.Board.Get(Square.Parse(from))
            ?? throw new InvalidOperationException($"No hay pieza en {from}.");
        return new Move(Square.Parse(from), Square.Parse(to), piece, Promotion: promotion, IsEnPassant: enPassant, Castling: castling);
    }

    private static bool IsLegal(Game game, string from, string to, PieceType? promotion = null, CastlingSide? castling = null, bool enPassant = false)
        => game.GenerateLegalMoves().Any(m =>
            m.From.Name == from
            && m.To.Name == to
            && m.Promotion == promotion
            && m.Castling == castling
            && m.IsEnPassant == enPassant);
}