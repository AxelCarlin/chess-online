using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class CasillaEntity
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public short CoordenadaX { get; set; }

    public short CoordenadaY { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual ICollection<MovimientoEntity> MovimientoIdCasillaDestinoNavigation { get; set; } = new List<MovimientoEntity>();

    public virtual ICollection<MovimientoEntity> MovimientoIdCasillaOrigenNavigation { get; set; } = new List<MovimientoEntity>();
}
