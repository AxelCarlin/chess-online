using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class RegistroAuditoriaEntity
{
    public int Id { get; set; }

    public string Entidad { get; set; } = null!;

    public int IdRegistro { get; set; }

    public string Accion { get; set; } = null!;

    public string? ValoresAnteriores { get; set; }

    public string? ValoresNuevos { get; set; }

    public DateTime FechaAccion { get; set; }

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
