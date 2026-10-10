using Chess.Application.CasosDeUso.Estadisticas;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Estadisticas;

/// <summary>
/// El caso de uso delega en el repositorio (mejora M2): la lógica de evaluación
/// de metas vive en <c>AplicarLogrosAsync</c>.
/// </summary>
public class DesbloquearLogroTests
{
    [Fact]
    public async Task Delega_en_el_repositorio_para_el_usuario_indicado()
    {
        var repo = new FakeEstadisticasRepository();
        var caso = new DesbloquearLogro(repo);

        var resultado = await caso.EjecutarAsync(42);

        Assert.True(resultado.IsSuccess);
        Assert.Equal([42], repo.AplicacionesDeLogros);
    }
}
