using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class RelojPartidaEntity
{
    public int Id { get; set; }

    public int TiempoInicial { get; set; }

    public int Incremento { get; set; }

    public int TiempoBlanco { get; set; }

    public int TiempoNegro { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdPartida { get; set; }

    public virtual ICollection<EventoRelojEntity> EventoReloj { get; set; } = new List<EventoRelojEntity>();

    public virtual PartidaEntity IdPartidaNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }
}
