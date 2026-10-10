using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Estadisticas;
using Chess.Application.Contracts;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Estadisticas;

/// <summary>
/// Autorización de los logros (mejora M2): la identidad sale del token y solo se
/// devuelven los logros del propio usuario.
/// </summary>
public class ObtenerLogrosUsuarioTests
{
    [Fact]
    public async Task Sin_usuario_autenticado_devuelve_no_autenticado()
    {
        var repo = new FakeEstadisticasRepository();
        var caso = new ObtenerLogrosUsuario(repo, new FakeCurrentUser(null));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Devuelve_los_logros_del_usuario_autenticado()
    {
        var repo = new FakeEstadisticasRepository().ConLogros(7,
        [
            new LogroDatos
            {
                Id = 3,
                Tipo = "Victorias",
                Descripcion = "Ganar la primera partida",
                Meta = 1,
                Progreso = 1,
                Desbloqueado = true,
                FechaDesbloqueo = DateTime.UtcNow,
            },
        ]);
        var caso = new ObtenerLogrosUsuario(repo, new FakeCurrentUser(7));

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        var logro = Assert.Single(resultado.Value!);
        Assert.Equal(3, logro.Id);
        Assert.True(logro.Desbloqueado);
        Assert.Equal(1, logro.Meta);
    }
}
