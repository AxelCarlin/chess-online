using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class SistemaClasificacionEntity
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public virtual ICollection<ClasificacionUsuarioEntity> ClasificacionUsuario { get; set; } = new List<ClasificacionUsuarioEntity>();

    public virtual ICollection<HistorialClasificacionEntity> HistorialClasificacion { get; set; } = new List<HistorialClasificacionEntity>();

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }
}
