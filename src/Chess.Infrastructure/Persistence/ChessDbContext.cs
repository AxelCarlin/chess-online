using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Punto de entrada EF Core a la base PostgreSQL existente (database-first).
/// El esquema NO se modifica: el modelo se adapta a la base mediante
/// <c>IEntityTypeConfiguration&lt;T&gt;</c> en <c>Persistence/Configurations</c>.
/// </summary>
public class ChessDbContext : DbContext
{
    public ChessDbContext(DbContextOptions<ChessDbContext> options)
        : base(options)
    {
    }

    public DbSet<CasillaEntity> Casillas => Set<CasillaEntity>();
    public DbSet<ClasificacionUsuarioEntity> ClasificacionesUsuario => Set<ClasificacionUsuarioEntity>();
    public DbSet<ColorPiezaEntity> ColoresPieza => Set<ColorPiezaEntity>();
    public DbSet<ConfiguracionPartidaEntity> ConfiguracionesPartida => Set<ConfiguracionPartidaEntity>();
    public DbSet<EmparejamientoEntity> Emparejamientos => Set<EmparejamientoEntity>();
    public DbSet<EstadisticaJugadorEntity> EstadisticasJugador => Set<EstadisticaJugadorEntity>();
    public DbSet<EstadoPartidaEntity> EstadosPartida => Set<EstadoPartidaEntity>();
    public DbSet<EstadoSolicitudEmparejamientoEntity> EstadosSolicitudEmparejamiento => Set<EstadoSolicitudEmparejamientoEntity>();
    public DbSet<EstadoUsuarioEntity> EstadosUsuario => Set<EstadoUsuarioEntity>();
    public DbSet<EventoPartidaEntity> EventosPartida => Set<EventoPartidaEntity>();
    public DbSet<EventoRelojEntity> EventosReloj => Set<EventoRelojEntity>();
    public DbSet<HistorialClasificacionEntity> HistorialesClasificacion => Set<HistorialClasificacionEntity>();
    public DbSet<LogroEntity> Logros => Set<LogroEntity>();
    public DbSet<LogroUsuarioEntity> LogrosUsuario => Set<LogroUsuarioEntity>();
    public DbSet<ModalidadPartidaEntity> ModalidadesPartida => Set<ModalidadPartidaEntity>();
    public DbSet<ModalidadTiempoEntity> ModalidadesTiempo => Set<ModalidadTiempoEntity>();
    public DbSet<MotivoFinalizacionPartidaEntity> MotivosFinalizacionPartida => Set<MotivoFinalizacionPartidaEntity>();
    public DbSet<MovimientoEntity> Movimientos => Set<MovimientoEntity>();
    public DbSet<PaisEntity> Paises => Set<PaisEntity>();
    public DbSet<ParticipantePartidaEntity> ParticipantesPartida => Set<ParticipantePartidaEntity>();
    public DbSet<PartidaEntity> Partidas => Set<PartidaEntity>();
    public DbSet<PerfilUsuarioEntity> PerfilesUsuario => Set<PerfilUsuarioEntity>();
    public DbSet<RachaUsuarioEntity> RachasUsuario => Set<RachaUsuarioEntity>();
    public DbSet<RegistroAuditoriaEntity> RegistrosAuditoria => Set<RegistroAuditoriaEntity>();
    public DbSet<RelojPartidaEntity> RelojesPartida => Set<RelojPartidaEntity>();
    public DbSet<ResultadoPartidaEntity> ResultadosPartida => Set<ResultadoPartidaEntity>();
    public DbSet<SesionUsuarioEntity> SesionesUsuario => Set<SesionUsuarioEntity>();
    public DbSet<SistemaClasificacionEntity> SistemasClasificacion => Set<SistemaClasificacionEntity>();
    public DbSet<SolicitudEmparejamientoEntity> SolicitudesEmparejamiento => Set<SolicitudEmparejamientoEntity>();
    public DbSet<TipoEventoPartidaEntity> TiposEventoPartida => Set<TipoEventoPartidaEntity>();
    public DbSet<TipoEventoRelojEntity> TiposEventoReloj => Set<TipoEventoRelojEntity>();
    public DbSet<TipoLogroEntity> TiposLogro => Set<TipoLogroEntity>();
    public DbSet<TipoMovimientoEntity> TiposMovimiento => Set<TipoMovimientoEntity>();
    public DbSet<TipoPartidaEntity> TiposPartida => Set<TipoPartidaEntity>();
    public DbSet<TipoPiezaEntity> TiposPieza => Set<TipoPiezaEntity>();
    public DbSet<TipoRachaEntity> TiposRacha => Set<TipoRachaEntity>();
    public DbSet<UsuarioEntity> Usuarios => Set<UsuarioEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChessDbContext).Assembly);
    }
}
