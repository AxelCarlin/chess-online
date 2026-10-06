using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class ModalidadPartidaEntity
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual ICollection<PartidaEntity> Partida { get; set; } = new List<PartidaEntity>();

    public virtual ICollection<SolicitudEmparejamientoEntity> SolicitudEmparejamiento { get; set; } = new List<SolicitudEmparejamientoEntity>();
}
