using Chess.Api.Realtime;
using Microsoft.Extensions.Options;

namespace Chess.Tests.Application;

/// <summary>
/// Unitarios de <see cref="GestorDesconexionesPartida"/> (estado en memoria del
/// período de gracia): registro, cancelación, expiración, múltiples partidas y
/// configuración del valor por defecto.
/// </summary>
public sealed class GestorDesconexionesPartidaTests
{
    private static GestorDesconexionesPartida Crear(int graciaSegundos = 180) =>
        new(Options.Create(new PartidaOptions { GraciaDesconexionSegundos = graciaSegundos }));

    [Fact]
    public void Gracia_por_defecto_es_180_sin_configuracion()
    {
        var gestor = new GestorDesconexionesPartida();

        Assert.Equal(PartidaOptions.GraciaDesconexionSegundosPorDefecto, gestor.GraciaSegundosPorDefecto);
        Assert.Equal(180, gestor.GraciaSegundosPorDefecto);
    }

    [Fact]
    public void Gracia_se_toma_de_las_opciones_vinculadas()
    {
        var gestor = Crear(graciaSegundos: 5);

        Assert.Equal(5, gestor.GraciaSegundosPorDefecto);
    }

    [Fact]
    public void Registrar_desconexion_la_deja_pendiente_con_su_fechalimite()
    {
        var gestor = Crear(graciaSegundos: 60);
        var antes = DateTime.UtcNow;

        gestor.RegistrarDesconexion(11, 22);

        var desc = gestor.ObtenerDesconexion(11, 22);
        Assert.NotNull(desc);
        Assert.Equal(11, desc!.IdPartida);
        Assert.Equal(22, desc.IdUsuario);
        Assert.True(desc.FechaDesconexion >= antes);
        Assert.Equal(desc.FechaDesconexion.AddSeconds(60), desc.FechaLimite);
        Assert.True(gestor.EstaDesconectado(11, 22));
    }

    [Fact]
    public void Registrar_con_gracia_explicita_la_respeta()
    {
        var gestor = Crear(graciaSegundos: 60);

        gestor.RegistrarDesconexion(1, 2, TimeSpan.FromSeconds(7));

        var desc = gestor.ObtenerDesconexion(1, 2)!;
        Assert.Equal(desc.FechaDesconexion.AddSeconds(7), desc.FechaLimite);
    }

    [Fact]
    public void Registrar_actualiza_una_desconexion_existente_del_mismo_participante()
    {
        var gestor = Crear(graciaSegundos: 100);
        gestor.RegistrarDesconexion(1, 2);
        var primera = gestor.ObtenerDesconexion(1, 2)!;

        gestor.RegistrarDesconexion(1, 2, TimeSpan.FromSeconds(1));

        var segunda = gestor.ObtenerDesconexion(1, 2)!;
        Assert.True(segunda.FechaDesconexion >= primera.FechaDesconexion);
        Assert.NotEqual(primera.FechaLimite, segunda.FechaLimite);
    }

    [Fact]
    public void Cancelar_una_desconexion_existente_devuelve_true_y_la_retira()
    {
        var gestor = Crear();
        gestor.RegistrarDesconexion(1, 2);

        var cancelada = gestor.CancelarDesconexion(1, 2);

        Assert.True(cancelada);
        Assert.False(gestor.EstaDesconectado(1, 2));
        Assert.Null(gestor.ObtenerDesconexion(1, 2));
    }

    [Fact]
    public void Cancelar_una_desconexion_inexistente_devuelve_false()
    {
        var gestor = Crear();

        Assert.False(gestor.CancelarDesconexion(1, 999));
    }

    [Fact]
    public void Desconexion_no_expirada_no_aparece_en_las_expiradas()
    {
        var gestor = Crear(graciaSegundos: 3600);
        gestor.RegistrarDesconexion(1, 2);

        var expiradas = gestor.ObtenerDesconexionesExpiradas(DateTime.UtcNow);

        Assert.Empty(expiradas);
    }

    [Fact]
    public void Desconexion_expirada_aparece_en_las_expiradas()
    {
        var gestor = Crear(graciaSegundos: 1);
        gestor.RegistrarDesconexion(1, 2);

        var expiradas = gestor.ObtenerDesconexionesExpiradas(DateTime.UtcNow.AddSeconds(2));

        var desc = Assert.Single(expiradas);
        Assert.Equal(1, desc.IdPartida);
        Assert.Equal(2, desc.IdUsuario);
    }

    [Fact]
    public void Solo_se_reportan_las_expiradas_de_un_conjunto()
    {
        var gestor = Crear(graciaSegundos: 3);
        gestor.RegistrarDesconexion(1, 1, TimeSpan.FromSeconds(1)); // expira
        gestor.RegistrarDesconexion(2, 2, TimeSpan.FromSeconds(300)); // no expira

        var expiradas = gestor.ObtenerDesconexionesExpiradas(DateTime.UtcNow.AddSeconds(2));

        var desc = Assert.Single(expiradas);
        Assert.Equal((1, 1), (desc.IdPartida, desc.IdUsuario));
    }

    [Fact]
    public void Multiples_partidas_y_usuarios_son_independientes()
    {
        var gestor = Crear(graciaSegundos: 60);
        gestor.RegistrarDesconexion(1, 10);
        gestor.RegistrarDesconexion(1, 20);
        gestor.RegistrarDesconexion(2, 10);

        Assert.True(gestor.EstaDesconectado(1, 10));
        Assert.True(gestor.EstaDesconectado(1, 20));
        Assert.True(gestor.EstaDesconectado(2, 10));

        gestor.CancelarDesconexion(1, 20);

        Assert.False(gestor.EstaDesconectado(1, 20));
        Assert.True(gestor.EstaDesconectado(1, 10));
        Assert.True(gestor.EstaDesconectado(2, 10));
    }

    [Fact]
    public void Remover_desconexion_la_elimina_del_registro()
    {
        var gestor = Crear();
        gestor.RegistrarDesconexion(5, 6);

        gestor.RemoverDesconexion(5, 6);

        Assert.False(gestor.EstaDesconectado(5, 6));
    }

    [Fact]
    public void Remover_desconexion_inexistente_no_lanza()
    {
        var gestor = Crear();

        gestor.RemoverDesconexion(5, 6);
    }

    [Fact]
    public void Limpiar_vacia_todos_los_registros()
    {
        var gestor = Crear();
        gestor.RegistrarDesconexion(1, 1);
        gestor.RegistrarDesconexion(2, 2);

        gestor.Limpiar();

        Assert.False(gestor.EstaDesconectado(1, 1));
        Assert.False(gestor.EstaDesconectado(2, 2));
        Assert.Empty(gestor.ObtenerDesconexionesExpiradas(DateTime.UtcNow));
    }
}