using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Catalogos;

public class ConsultarCatalogosMatchmakingTests
{
    [Fact]
    public async Task Mapea_los_catalogos_del_repositorio_al_contrato()
    {
        var datos = new CatalogosMatchmakingDatos(
            new[] { new OpcionCatalogoDatos(1, "En línea") },
            new[] { new OpcionCatalogoDatos(1, "Estándar") },
            new[] { new ConfiguracionCatalogoDatos(248, 600, 0, 1, "Bullet") });
        var repositorio = new FakeCatalogoRepository(datos);
        var caso = new ConsultarCatalogosMatchmaking(repositorio);

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        var dto = resultado.Value!;
        var tipo = Assert.Single(dto.TiposPartida);
        Assert.Equal(1, tipo.Id);
        Assert.Equal("En línea", tipo.Descripcion);
        var modalidad = Assert.Single(dto.ModalidadesPartida);
        Assert.Equal("Estándar", modalidad.Descripcion);
        var config = Assert.Single(dto.Configuraciones);
        Assert.Equal(248, config.Id);
        Assert.Equal(600, config.TiempoInicial);
        Assert.Equal(0, config.Incremento);
        Assert.Equal(1, config.IdModalidadTiempo);
        Assert.Equal("Bullet", config.ModalidadTiempo);
        Assert.Equal(1, repositorio.Llamadas);
    }

    [Fact]
    public async Task Sin_catalogos_devuelve_listas_vacias()
    {
        var caso = new ConsultarCatalogosMatchmaking(new FakeCatalogoRepository());

        var resultado = await caso.EjecutarAsync();

        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value!.TiposPartida);
        Assert.Empty(resultado.Value!.ModalidadesPartida);
        Assert.Empty(resultado.Value!.Configuraciones);
    }
}
