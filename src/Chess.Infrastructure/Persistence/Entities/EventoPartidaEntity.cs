using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class EventoPartidaEntity
{
    public int Id { get; set; }

    public string? Descripcion { get; set; }

    public DateTime FechaEvento { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdPartida { get; set; }

    public int? IdUsuario { get; set; }

    public int IdTipoEventoPartida { get; set; }

    public virtual PartidaEntity IdPartidaNavigation { get; set; } = null!;

    public virtual TipoEventoPartidaEntity IdTipoEventoPartidaNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity? IdUsuarioNavigation { get; set; }
}
