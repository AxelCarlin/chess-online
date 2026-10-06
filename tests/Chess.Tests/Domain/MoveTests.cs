using Chess.Domain;

namespace Chess.Tests.Domain;

/// <summary>
/// Reglas de movimiento de cada pieza y rechazos explícitos de la validación.
/// </summary>
public class MoveTests
{
    private static Game New(string fen) => Game.FromFen(fen);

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

    // ── Peón ──────────────────────────────────────────────────────────────

    [Fact]
    public void Peon_Se_Mueve_Un_Paso_Hacia_Adelante()
    {
        var game = New(Fen.Initial);
        Assert.True(IsLegal(game, "e2", "e3"));
        Assert.True(IsLegal(game, "a2", "a3"));
        Assert.False(IsLegal(game, "e2", "e5")); // más de dos pasos nunca
    }

    [Fact]
    public void Peon_Doble_Avance_Solo_Desde_La_Fila_Inicial()
    {
        var game = New(Fen.Initial);
        Assert.True(IsLegal(game, "e2", "e4"));
        Assert.True(IsLegal(game, "d2", "d4"));
        Assert.True(IsLegal(game, "a2", "a4"));
        Assert.False(IsLegal(game, "e3", "e5")); // el peón en la fila 3 no dobla
    }

    [Fact]
    public void Peon_Captura_En_Diagonal()
    {
        var game = New("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1");
        Assert.True(IsLegal(game, "e4", "d5"));
        Assert.True(IsLegal(game, "e4", "e5")); // avance libre
        Assert.False(IsLegal(game, "e4", "f5")); // diagonal vacía: no se puede
        Assert.False(IsLegal(game, "e4", "e3")); // el peón no retrocede
    }

    [Fact]
    public void Peon_Bloqueado_No_Avanza()
    {
        var game = New("4k3/8/8/4p3/4P3/8/8/4K3 w - - 0 1");
        Assert.False(IsLegal(game, "e4", "e5"));
        Assert.Equal(0, game.GenerateLegalMoves().Count(m => m.From.Name == "e4"));
    }

    // ── Caballo ────────────────────────────────────────────────────────────

    [Fact]
    public void Caballo_Mueve_En_L()
    {
        var game = New(Fen.Initial);
        Assert.True(IsLegal(game, "g1", "f3"));
        Assert.True(IsLegal(game, "g1", "h3"));
        Assert.True(IsLegal(game, "b1", "c3"));
        Assert.True(IsLegal(game, "b1", "a3"));
        Assert.False(IsLegal(game, "g1", "e5")); // no es una "L"
    }

    [Fact]
    public void Caballo_Salta_Sobre_Piezas()
    {
        // El caballo no se ve afectado por la ocupación de casillas adyacentes:
        // salta por encima y sólo exige que el destino esté vacío o sea captura.
        var game = New("4k3/8/8/8/8/8/PPP5/1N2K3 w - - 0 1"); // peones a2,b2,c2
        Assert.True(IsLegal(game, "b1", "c3"));
        Assert.True(IsLegal(game, "b1", "a3"));
        Assert.True(IsLegal(game, "b1", "d2"));
    }

    // ── Alfil ──────────────────────────────────────────────────────────────

    [Fact]
    public void Alfil_Bloqueado_En_La_Posicion_Inicial()
    {
        var game = New(Fen.Initial);
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.From.Name == "c1");
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.From.Name == "f1");
    }

    [Fact]
    public void Alfil_Desliza_Por_Las_Diagonales()
    {
        var game = New("4k3/8/8/8/2B5/8/8/4K3 w - - 0 1");
        Assert.True(IsLegal(game, "c4", "e6"));
        Assert.True(IsLegal(game, "c4", "g8"));
        Assert.True(IsLegal(game, "c4", "a6"));
        Assert.True(IsLegal(game, "c4", "a2"));
        Assert.True(IsLegal(game, "c4", "d3"));
        Assert.False(IsLegal(game, "c4", "c6")); // no es diagonal
    }

    [Fact]
    public void Alfil_Se_Detiene_Ante_Una_Pieza()
    {
        var game = New("4k3/8/8/3p4/2B5/8/8/4K3 w - - 0 1"); // peón negro d5
        Assert.True(IsLegal(game, "c4", "d5")); // captura
        Assert.False(IsLegal(game, "c4", "e6")); // bloqueado tras el peón
        Assert.True(IsLegal(game, "c4", "a6")); // dirección opuesta libre
    }

    // ── Torre ──────────────────────────────────────────────────────────────

    [Fact]
    public void Torre_Desliza_Por_Archivo_Y_Fila()
    {
        var game = New("4k3/8/8/8/8/8/8/R3K3 w - - 0 1");
        Assert.True(IsLegal(game, "a1", "a5"));
        Assert.True(IsLegal(game, "a1", "a8"));
        Assert.True(IsLegal(game, "a1", "c1"));
        Assert.False(IsLegal(game, "a1", "h1")); // bloqueada por el rey en e1
    }

    [Fact]
    public void Torre_Se_Detiene_Ante_Una_Pieza()
    {
        var game = New("4k3/8/8/8/8/8/8/R2rK3 w - - 0 1"); // torre negra d1
        Assert.True(IsLegal(game, "a1", "d1")); // captura la torre negra
        Assert.False(IsLegal(game, "a1", "e1")); // bloqueada por el rey propio
    }

    // ── Dama ───────────────────────────────────────────────────────────────

    [Fact]
    public void Dama_Desliza_En_Todas_Direcciones()
    {
        var game = New("4k3/8/8/8/8/8/8/Q3K3 w - - 0 1");
        Assert.True(IsLegal(game, "a1", "a8")); // archivo
        Assert.True(IsLegal(game, "a1", "d1")); // fila
        Assert.True(IsLegal(game, "a1", "g7")); // diagonal
        Assert.False(IsLegal(game, "a1", "h1")); // bloqueada por el rey en e1
    }

    // ── Rey ────────────────────────────────────────────────────────────────

    [Fact]
    public void Rey_Mueve_Una_Casilla_En_Cualquier_Direccion()
    {
        var game = New("4k3/8/8/8/8/8/8/4K3 w - - 0 1");
        Assert.True(IsLegal(game, "e1", "d1"));
        Assert.True(IsLegal(game, "e1", "d2"));
        Assert.True(IsLegal(game, "e1", "e2"));
        Assert.True(IsLegal(game, "e1", "f1"));
        Assert.True(IsLegal(game, "e1", "f2"));
        Assert.False(IsLegal(game, "e1", "e3"));
        Assert.False(IsLegal(game, "e1", "g1"));
        Assert.Equal(5, game.GenerateLegalMoves().Count(m => m.From.Name == "e1"));
    }

    [Fact]
    public void Rey_No_Entra_En_Una_Casilla_Atacada()
    {
        var game = New("4k3/8/8/8/8/5r2/8/4K3 w - - 0 1"); // torre negra f3
        Assert.False(IsLegal(game, "e1", "f1")); // f1 atacada
        Assert.False(IsLegal(game, "e1", "f2")); // f2 atacada
        Assert.True(IsLegal(game, "e1", "d1"));
        Assert.True(IsLegal(game, "e1", "d2"));
        Assert.True(IsLegal(game, "e1", "e2"));
    }

    [Fact]
    public void Rey_No_Captura_Pieza_Protegida_Ni_Se_Aproxima_Al_Rey_Rival()
    {
        var game = New("8/8/4k3/5p2/4K3/8/8/8 w - - 0 1");
        Assert.True(game.IsCheck); // el peón f5 da jaque
        Assert.False(IsLegal(game, "e4", "f5")); // protegido por el rey negro
        Assert.False(IsLegal(game, "e4", "e5")); // adyacente al rey negro
        Assert.True(IsLegal(game, "e4", "d3"));
        Assert.True(IsLegal(game, "e4", "f3"));
        Assert.Equal(5, game.GenerateLegalMoves().Count);
    }

    // ── Validación explícita ───────────────────────────────────────────────

    [Fact]
    public void Peon_Clavado_No_Puede_Exponer_Al_Rey()
    {
        // Peón e5 clavado por la torre negra a5: si se mueve, la torre ataca al
        // rey blanco g5 por la quinta fila.
        var game = New("4k3/8/8/r3P1K1/8/8/8/8 w - - 0 1");
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.From.Name == "e5");
        Assert.True(IsLegal(game, "g5", "h4")); // el rey sí se mueve
        var validation = game.Validate(MoveTo(game, "e5", "e6"));
        Assert.False(validation.Valid);
        Assert.Contains("jaque", validation.Reason);
    }

    [Fact]
    public void Turno_Incorrecto_Es_Rechazado()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(MoveTo(game, "e7", "e5"));
        Assert.False(validation.Valid);
        Assert.Contains("turno", validation.Reason);
        Assert.DoesNotContain(game.GenerateLegalMoves(), m => m.Piece.Color == Color.Black);
    }

    [Fact]
    public void Movimiento_No_Conforme_A_La_Pieza_Es_Rechazado()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(MoveTo(game, "g1", "e5"));
        Assert.False(validation.Valid);
        Assert.Contains("reglas de la pieza", validation.Reason);
    }

    [Fact]
    public void Casilla_Vacia_Es_Rechazada()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(new Move(Square.Parse("e3"), Square.Parse("e4"), new Piece(PieceType.Pawn, Color.White)));
        Assert.False(validation.Valid);
        Assert.Contains("No hay ninguna pieza", validation.Reason);
    }

    [Fact]
    public void Destino_Igual_Al_Origen_Es_Rechazado()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(MoveTo(game, "e2", "e2"));
        Assert.False(validation.Valid);
        Assert.Contains("igual al origen", validation.Reason);
    }

    [Fact]
    public void Pieza_Incorrecta_En_La_Casilla_Es_Rechazada()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(new Move(Square.Parse("e2"), Square.Parse("e4"), new Piece(PieceType.Knight, Color.White)));
        Assert.False(validation.Valid);
        Assert.Contains("no coincide", validation.Reason);
    }

    [Fact]
    public void Promocion_A_Pieza_Invalida_Es_Rechazada()
    {
        var game = New("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1");
        var pawn = game.Position.Board.Get(Square.Parse("d7"))!;
        var toKing = game.Validate(new Move(Square.Parse("d7"), Square.Parse("d8"), pawn, Promotion: PieceType.King));
        Assert.False(toKing.Valid);
        Assert.Contains("Dama, Torre, Alfil o Caballo", toKing.Reason);

        var toPawn = game.Validate(new Move(Square.Parse("d7"), Square.Parse("d8"), pawn, Promotion: PieceType.Pawn));
        Assert.False(toPawn.Valid);

        var without = game.Validate(new Move(Square.Parse("d7"), Square.Parse("d8"), pawn));
        Assert.False(without.Valid); // la promoción válida exige elegir pieza
    }

    [Fact]
    public void Promocion_Fuera_De_La_Ultima_Fila_Es_Rechazada()
    {
        var game = New(Fen.Initial);
        var validation = game.Validate(MoveTo(game, "e2", "e4", promotion: PieceType.Queen));
        Assert.False(validation.Valid);
        Assert.Contains("última fila", validation.Reason);
    }

    // ── Representación determinista (UCI) ─────────────────────────────────

    [Fact]
    public void Movimiento_Tiene_Identificador_UCI_Determinista()
    {
        var game = New(Fen.Initial);
        var e4 = game.GenerateLegalMoves().Single(m => m.ToUci() == "e2e4");
        Assert.Equal("e2e4", e4.ToUci());
        var promo = New("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1");
        Assert.Contains(promo.GenerateLegalMoves(), m => m.ToUci() == "d7d8q");
    }
}