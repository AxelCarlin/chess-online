using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class SesionUsuarioEntity
{
    public int Id { get; set; }

    public string Token { get; set; } = null!;

    public DateTime FechaInicio { get; set; }

    public DateTime FechaExpiracion { get; set; }

    public DateTime? FechaUltimaActividad { get; set; }

    public string? DireccionIp { get; set; }

    public string? AgenteUsuario { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdUsuario { get; set; }

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
