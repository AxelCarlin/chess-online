using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class EmparejamientoEntity
{
    public int Id { get; set; }

    public DateTime FechaEmparejamiento { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdSolicitudEmparejamiento1 { get; set; }

    public int IdSolicitudEmparejamiento2 { get; set; }

    public int? IdPartida { get; set; }

    public virtual PartidaEntity? IdPartidaNavigation { get; set; }

    public virtual SolicitudEmparejamientoEntity IdSolicitudEmparejamiento1Navigation { get; set; } = null!;

    public virtual SolicitudEmparejamientoEntity IdSolicitudEmparejamiento2Navigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }
}
