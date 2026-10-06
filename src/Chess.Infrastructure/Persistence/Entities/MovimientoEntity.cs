using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class MovimientoEntity
{
    public int Id { get; set; }

    public int Numero { get; set; }

    public string Notacion { get; set; } = null!;

    public string FEN { get; set; } = null!;

    public DateTime FechaMovimiento { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdPartida { get; set; }

    public int IdUsuario { get; set; }

    public int IdColorPieza { get; set; }

    public int IdTipoMovimiento { get; set; }

    public int IdCasillaOrigen { get; set; }

    public int IdCasillaDestino { get; set; }

    public int? IdTipoPiezaPromocion { get; set; }

    public virtual CasillaEntity IdCasillaDestinoNavigation { get; set; } = null!;

    public virtual CasillaEntity IdCasillaOrigenNavigation { get; set; } = null!;

    public virtual ColorPiezaEntity IdColorPiezaNavigation { get; set; } = null!;

    public virtual PartidaEntity IdPartidaNavigation { get; set; } = null!;

    public virtual TipoMovimientoEntity IdTipoMovimientoNavigation { get; set; } = null!;

    public virtual TipoPiezaEntity? IdTipoPiezaPromocionNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
