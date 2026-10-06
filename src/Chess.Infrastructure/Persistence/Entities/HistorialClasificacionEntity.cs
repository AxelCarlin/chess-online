using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class HistorialClasificacionEntity
{
    public int Id { get; set; }

    public int PuntuacionAnterior { get; set; }

    public int PuntuacionNueva { get; set; }

    public DateTime FechaCambio { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdUsuario { get; set; }

    public int? IdPartida { get; set; }

    public int IdSistemaClasificacion { get; set; }

    public virtual PartidaEntity? IdPartidaNavigation { get; set; }

    public virtual SistemaClasificacionEntity IdSistemaClasificacionNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
