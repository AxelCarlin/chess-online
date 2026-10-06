using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class RachaUsuarioEntity
{
    public int Id { get; set; }

    public int ValorActual { get; set; }

    public int ValorMaximo { get; set; }

    public DateTime? FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdUsuario { get; set; }

    public int IdTipoRacha { get; set; }

    public virtual TipoRachaEntity IdTipoRachaNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
