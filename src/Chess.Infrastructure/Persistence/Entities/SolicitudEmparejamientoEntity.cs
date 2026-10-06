using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class SolicitudEmparejamientoEntity
{
    public int Id { get; set; }

    public DateTime FechaSolicitud { get; set; }

    public DateTime? FechaAtencion { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdUsuario { get; set; }

    public int IdTipoPartida { get; set; }

    public int IdModalidadPartida { get; set; }

    public int IdConfiguracionPartida { get; set; }

    public int IdEstadoSolicitudEmparejamiento { get; set; }

    public virtual ICollection<EmparejamientoEntity> EmparejamientoIdSolicitudEmparejamiento1Navigation { get; set; } = new List<EmparejamientoEntity>();

    public virtual ICollection<EmparejamientoEntity> EmparejamientoIdSolicitudEmparejamiento2Navigation { get; set; } = new List<EmparejamientoEntity>();

    public virtual ConfiguracionPartidaEntity IdConfiguracionPartidaNavigation { get; set; } = null!;

    public virtual EstadoSolicitudEmparejamientoEntity IdEstadoSolicitudEmparejamientoNavigation { get; set; } = null!;

    public virtual ModalidadPartidaEntity IdModalidadPartidaNavigation { get; set; } = null!;

    public virtual TipoPartidaEntity IdTipoPartidaNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
