using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class LogroEntity
{
    public int Id { get; set; }

    public string Descripcion { get; set; } = null!;

    public int Meta { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdTipoLogro { get; set; }

    public virtual TipoLogroEntity IdTipoLogroNavigation { get; set; } = null!;

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual ICollection<LogroUsuarioEntity> LogroUsuario { get; set; } = new List<LogroUsuarioEntity>();
}
