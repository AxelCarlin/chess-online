using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class UsuarioEntity
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string Correo { get; set; } = null!;

    public string ContrasenaHash { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdEstadoUsuario { get; set; }

    public virtual ICollection<CasillaEntity> CasillaIdUsuarioCreaNavigation { get; set; } = new List<CasillaEntity>();

    public virtual ICollection<CasillaEntity> CasillaIdUsuarioModificaNavigation { get; set; } = new List<CasillaEntity>();

    public virtual ICollection<ClasificacionUsuarioEntity> ClasificacionUsuarioIdUsuarioCreaNavigation { get; set; } = new List<ClasificacionUsuarioEntity>();

    public virtual ICollection<ClasificacionUsuarioEntity> ClasificacionUsuarioIdUsuarioModificaNavigation { get; set; } = new List<ClasificacionUsuarioEntity>();

    public virtual ICollection<ClasificacionUsuarioEntity> ClasificacionUsuarioIdUsuarioNavigation { get; set; } = new List<ClasificacionUsuarioEntity>();

    public virtual ICollection<ColorPiezaEntity> ColorPiezaIdUsuarioCreaNavigation { get; set; } = new List<ColorPiezaEntity>();

    public virtual ICollection<ColorPiezaEntity> ColorPiezaIdUsuarioModificaNavigation { get; set; } = new List<ColorPiezaEntity>();

    public virtual ICollection<ConfiguracionPartidaEntity> ConfiguracionPartidaIdUsuarioCreaNavigation { get; set; } = new List<ConfiguracionPartidaEntity>();

    public virtual ICollection<ConfiguracionPartidaEntity> ConfiguracionPartidaIdUsuarioModificaNavigation { get; set; } = new List<ConfiguracionPartidaEntity>();

    public virtual ICollection<EmparejamientoEntity> EmparejamientoIdUsuarioCreaNavigation { get; set; } = new List<EmparejamientoEntity>();

    public virtual ICollection<EmparejamientoEntity> EmparejamientoIdUsuarioModificaNavigation { get; set; } = new List<EmparejamientoEntity>();

    public virtual ICollection<EstadisticaJugadorEntity> EstadisticaJugadorIdUsuarioCreaNavigation { get; set; } = new List<EstadisticaJugadorEntity>();

    public virtual ICollection<EstadisticaJugadorEntity> EstadisticaJugadorIdUsuarioModificaNavigation { get; set; } = new List<EstadisticaJugadorEntity>();

    public virtual ICollection<EstadisticaJugadorEntity> EstadisticaJugadorIdUsuarioNavigation { get; set; } = new List<EstadisticaJugadorEntity>();

    public virtual ICollection<EstadoPartidaEntity> EstadoPartidaIdUsuarioCreaNavigation { get; set; } = new List<EstadoPartidaEntity>();

    public virtual ICollection<EstadoPartidaEntity> EstadoPartidaIdUsuarioModificaNavigation { get; set; } = new List<EstadoPartidaEntity>();

    public virtual ICollection<EstadoSolicitudEmparejamientoEntity> EstadoSolicitudEmparejamientoIdUsuarioCreaNavigation { get; set; } = new List<EstadoSolicitudEmparejamientoEntity>();

    public virtual ICollection<EstadoSolicitudEmparejamientoEntity> EstadoSolicitudEmparejamientoIdUsuarioModificaNavigation { get; set; } = new List<EstadoSolicitudEmparejamientoEntity>();

    public virtual ICollection<EstadoUsuarioEntity> EstadoUsuarioIdUsuarioCreaNavigation { get; set; } = new List<EstadoUsuarioEntity>();

    public virtual ICollection<EstadoUsuarioEntity> EstadoUsuarioIdUsuarioModificaNavigation { get; set; } = new List<EstadoUsuarioEntity>();

    public virtual ICollection<EventoPartidaEntity> EventoPartidaIdUsuarioCreaNavigation { get; set; } = new List<EventoPartidaEntity>();

    public virtual ICollection<EventoPartidaEntity> EventoPartidaIdUsuarioModificaNavigation { get; set; } = new List<EventoPartidaEntity>();

    public virtual ICollection<EventoPartidaEntity> EventoPartidaIdUsuarioNavigation { get; set; } = new List<EventoPartidaEntity>();

    public virtual ICollection<EventoRelojEntity> EventoRelojIdUsuarioCreaNavigation { get; set; } = new List<EventoRelojEntity>();

    public virtual ICollection<EventoRelojEntity> EventoRelojIdUsuarioModificaNavigation { get; set; } = new List<EventoRelojEntity>();

    public virtual ICollection<EventoRelojEntity> EventoRelojIdUsuarioNavigation { get; set; } = new List<EventoRelojEntity>();

    public virtual ICollection<HistorialClasificacionEntity> HistorialClasificacionIdUsuarioCreaNavigation { get; set; } = new List<HistorialClasificacionEntity>();

    public virtual ICollection<HistorialClasificacionEntity> HistorialClasificacionIdUsuarioModificaNavigation { get; set; } = new List<HistorialClasificacionEntity>();

    public virtual ICollection<HistorialClasificacionEntity> HistorialClasificacionIdUsuarioNavigation { get; set; } = new List<HistorialClasificacionEntity>();

    public virtual EstadoUsuarioEntity IdEstadoUsuarioNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual ICollection<UsuarioEntity> InverseIdUsuarioCreaNavigation { get; set; } = new List<UsuarioEntity>();

    public virtual ICollection<UsuarioEntity> InverseIdUsuarioModificaNavigation { get; set; } = new List<UsuarioEntity>();

    public virtual ICollection<LogroEntity> LogroIdUsuarioCreaNavigation { get; set; } = new List<LogroEntity>();

    public virtual ICollection<LogroEntity> LogroIdUsuarioModificaNavigation { get; set; } = new List<LogroEntity>();

    public virtual ICollection<LogroUsuarioEntity> LogroUsuarioIdUsuarioCreaNavigation { get; set; } = new List<LogroUsuarioEntity>();

    public virtual ICollection<LogroUsuarioEntity> LogroUsuarioIdUsuarioModificaNavigation { get; set; } = new List<LogroUsuarioEntity>();

    public virtual ICollection<LogroUsuarioEntity> LogroUsuarioIdUsuarioNavigation { get; set; } = new List<LogroUsuarioEntity>();

    public virtual ICollection<ModalidadPartidaEntity> ModalidadPartidaIdUsuarioCreaNavigation { get; set; } = new List<ModalidadPartidaEntity>();

    public virtual ICollection<ModalidadPartidaEntity> ModalidadPartidaIdUsuarioModificaNavigation { get; set; } = new List<ModalidadPartidaEntity>();

    public virtual ICollection<ModalidadTiempoEntity> ModalidadTiempoIdUsuarioCreaNavigation { get; set; } = new List<ModalidadTiempoEntity>();

    public virtual ICollection<ModalidadTiempoEntity> ModalidadTiempoIdUsuarioModificaNavigation { get; set; } = new List<ModalidadTiempoEntity>();

    public virtual ICollection<MotivoFinalizacionPartidaEntity> MotivoFinalizacionPartidaIdUsuarioCreaNavigation { get; set; } = new List<MotivoFinalizacionPartidaEntity>();

    public virtual ICollection<MotivoFinalizacionPartidaEntity> MotivoFinalizacionPartidaIdUsuarioModificaNavigation { get; set; } = new List<MotivoFinalizacionPartidaEntity>();

    public virtual ICollection<MovimientoEntity> MovimientoIdUsuarioCreaNavigation { get; set; } = new List<MovimientoEntity>();

    public virtual ICollection<MovimientoEntity> MovimientoIdUsuarioModificaNavigation { get; set; } = new List<MovimientoEntity>();

    public virtual ICollection<MovimientoEntity> MovimientoIdUsuarioNavigation { get; set; } = new List<MovimientoEntity>();

    public virtual ICollection<PaisEntity> PaisIdUsuarioCreaNavigation { get; set; } = new List<PaisEntity>();

    public virtual ICollection<PaisEntity> PaisIdUsuarioModificaNavigation { get; set; } = new List<PaisEntity>();

    public virtual ICollection<ParticipantePartidaEntity> ParticipantePartidaIdUsuarioCreaNavigation { get; set; } = new List<ParticipantePartidaEntity>();

    public virtual ICollection<ParticipantePartidaEntity> ParticipantePartidaIdUsuarioModificaNavigation { get; set; } = new List<ParticipantePartidaEntity>();

    public virtual ICollection<ParticipantePartidaEntity> ParticipantePartidaIdUsuarioNavigation { get; set; } = new List<ParticipantePartidaEntity>();

    public virtual ICollection<PartidaEntity> PartidaIdUsuarioCreaNavigation { get; set; } = new List<PartidaEntity>();

    public virtual ICollection<PartidaEntity> PartidaIdUsuarioModificaNavigation { get; set; } = new List<PartidaEntity>();

    public virtual ICollection<PerfilUsuarioEntity> PerfilUsuarioIdUsuarioCreaNavigation { get; set; } = new List<PerfilUsuarioEntity>();

    public virtual ICollection<PerfilUsuarioEntity> PerfilUsuarioIdUsuarioModificaNavigation { get; set; } = new List<PerfilUsuarioEntity>();

    public virtual ICollection<PerfilUsuarioEntity> PerfilUsuarioIdUsuarioNavigation { get; set; } = new List<PerfilUsuarioEntity>();

    public virtual ICollection<RachaUsuarioEntity> RachaUsuarioIdUsuarioCreaNavigation { get; set; } = new List<RachaUsuarioEntity>();

    public virtual ICollection<RachaUsuarioEntity> RachaUsuarioIdUsuarioModificaNavigation { get; set; } = new List<RachaUsuarioEntity>();

    public virtual ICollection<RachaUsuarioEntity> RachaUsuarioIdUsuarioNavigation { get; set; } = new List<RachaUsuarioEntity>();

    public virtual ICollection<RegistroAuditoriaEntity> RegistroAuditoriaIdUsuarioCreaNavigation { get; set; } = new List<RegistroAuditoriaEntity>();

    public virtual ICollection<RegistroAuditoriaEntity> RegistroAuditoriaIdUsuarioModificaNavigation { get; set; } = new List<RegistroAuditoriaEntity>();

    public virtual ICollection<RegistroAuditoriaEntity> RegistroAuditoriaIdUsuarioNavigation { get; set; } = new List<RegistroAuditoriaEntity>();

    public virtual ICollection<RelojPartidaEntity> RelojPartidaIdUsuarioCreaNavigation { get; set; } = new List<RelojPartidaEntity>();

    public virtual ICollection<RelojPartidaEntity> RelojPartidaIdUsuarioModificaNavigation { get; set; } = new List<RelojPartidaEntity>();

    public virtual ICollection<ResultadoPartidaEntity> ResultadoPartidaIdUsuarioCreaNavigation { get; set; } = new List<ResultadoPartidaEntity>();

    public virtual ICollection<ResultadoPartidaEntity> ResultadoPartidaIdUsuarioModificaNavigation { get; set; } = new List<ResultadoPartidaEntity>();

    public virtual ICollection<SesionUsuarioEntity> SesionUsuarioIdUsuarioCreaNavigation { get; set; } = new List<SesionUsuarioEntity>();

    public virtual ICollection<SesionUsuarioEntity> SesionUsuarioIdUsuarioModificaNavigation { get; set; } = new List<SesionUsuarioEntity>();

    public virtual ICollection<SesionUsuarioEntity> SesionUsuarioIdUsuarioNavigation { get; set; } = new List<SesionUsuarioEntity>();

    public virtual ICollection<SistemaClasificacionEntity> SistemaClasificacionIdUsuarioCreaNavigation { get; set; } = new List<SistemaClasificacionEntity>();

    public virtual ICollection<SistemaClasificacionEntity> SistemaClasificacionIdUsuarioModificaNavigation { get; set; } = new List<SistemaClasificacionEntity>();

    public virtual ICollection<SolicitudEmparejamientoEntity> SolicitudEmparejamientoIdUsuarioCreaNavigation { get; set; } = new List<SolicitudEmparejamientoEntity>();

    public virtual ICollection<SolicitudEmparejamientoEntity> SolicitudEmparejamientoIdUsuarioModificaNavigation { get; set; } = new List<SolicitudEmparejamientoEntity>();

    public virtual ICollection<SolicitudEmparejamientoEntity> SolicitudEmparejamientoIdUsuarioNavigation { get; set; } = new List<SolicitudEmparejamientoEntity>();

    public virtual ICollection<TipoEventoPartidaEntity> TipoEventoPartidaIdUsuarioCreaNavigation { get; set; } = new List<TipoEventoPartidaEntity>();

    public virtual ICollection<TipoEventoPartidaEntity> TipoEventoPartidaIdUsuarioModificaNavigation { get; set; } = new List<TipoEventoPartidaEntity>();

    public virtual ICollection<TipoEventoRelojEntity> TipoEventoRelojIdUsuarioCreaNavigation { get; set; } = new List<TipoEventoRelojEntity>();

    public virtual ICollection<TipoEventoRelojEntity> TipoEventoRelojIdUsuarioModificaNavigation { get; set; } = new List<TipoEventoRelojEntity>();

    public virtual ICollection<TipoLogroEntity> TipoLogroIdUsuarioCreaNavigation { get; set; } = new List<TipoLogroEntity>();

    public virtual ICollection<TipoLogroEntity> TipoLogroIdUsuarioModificaNavigation { get; set; } = new List<TipoLogroEntity>();

    public virtual ICollection<TipoMovimientoEntity> TipoMovimientoIdUsuarioCreaNavigation { get; set; } = new List<TipoMovimientoEntity>();

    public virtual ICollection<TipoMovimientoEntity> TipoMovimientoIdUsuarioModificaNavigation { get; set; } = new List<TipoMovimientoEntity>();

    public virtual ICollection<TipoPartidaEntity> TipoPartidaIdUsuarioCreaNavigation { get; set; } = new List<TipoPartidaEntity>();

    public virtual ICollection<TipoPartidaEntity> TipoPartidaIdUsuarioModificaNavigation { get; set; } = new List<TipoPartidaEntity>();

    public virtual ICollection<TipoPiezaEntity> TipoPiezaIdUsuarioCreaNavigation { get; set; } = new List<TipoPiezaEntity>();

    public virtual ICollection<TipoPiezaEntity> TipoPiezaIdUsuarioModificaNavigation { get; set; } = new List<TipoPiezaEntity>();

    public virtual ICollection<TipoRachaEntity> TipoRachaIdUsuarioCreaNavigation { get; set; } = new List<TipoRachaEntity>();

    public virtual ICollection<TipoRachaEntity> TipoRachaIdUsuarioModificaNavigation { get; set; } = new List<TipoRachaEntity>();
}
