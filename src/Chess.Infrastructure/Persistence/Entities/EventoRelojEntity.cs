using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class EventoRelojEntity
{
    public int Id { get; set; }

    public int TiempoRestante { get; set; }

    public DateTime FechaEvento { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdRelojPartida { get; set; }

    public int IdUsuario { get; set; }

    public int IdTipoEventoReloj { get; set; }

    public virtual RelojPartidaEntity IdRelojPartidaNavigation { get; set; } = null!;

    public virtual TipoEventoRelojEntity IdTipoEventoRelojNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
