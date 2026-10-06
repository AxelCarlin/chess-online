using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class PartidaEntity
{
    public int Id { get; set; }

    public string Codigo { get; set; } = null!;

    public DateTime? FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdTipoPartida { get; set; }

    public int IdModalidadPartida { get; set; }

    public int IdEstadoPartida { get; set; }

    public int? IdResultadoPartida { get; set; }

    public int? IdMotivoFinalizacionPartida { get; set; }

    public int IdConfiguracionPartida { get; set; }

    public virtual ICollection<EmparejamientoEntity> Emparejamiento { get; set; } = new List<EmparejamientoEntity>();

    public virtual ICollection<EventoPartidaEntity> EventoPartida { get; set; } = new List<EventoPartidaEntity>();

    public virtual ICollection<HistorialClasificacionEntity> HistorialClasificacion { get; set; } = new List<HistorialClasificacionEntity>();

    public virtual ConfiguracionPartidaEntity IdConfiguracionPartidaNavigation { get; set; } = null!;

    public virtual EstadoPartidaEntity IdEstadoPartidaNavigation { get; set; } = null!;

    public virtual ModalidadPartidaEntity IdModalidadPartidaNavigation { get; set; } = null!;

    public virtual MotivoFinalizacionPartidaEntity? IdMotivoFinalizacionPartidaNavigation { get; set; }

    public virtual ResultadoPartidaEntity? IdResultadoPartidaNavigation { get; set; }

    public virtual TipoPartidaEntity IdTipoPartidaNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual ICollection<MovimientoEntity> Movimiento { get; set; } = new List<MovimientoEntity>();

    public virtual ICollection<ParticipantePartidaEntity> ParticipantePartida { get; set; } = new List<ParticipantePartidaEntity>();

    public virtual ICollection<RelojPartidaEntity> RelojPartida { get; set; } = new List<RelojPartidaEntity>();
}
