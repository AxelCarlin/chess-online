using System;
using System.Collections.Generic;

namespace Chess.Infrastructure.Persistence.Entities;

public partial class PerfilUsuarioEntity
{
    public int Id { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string? FotoPerfil { get; set; }

    public string? Biografia { get; set; }

    public DateTime? FechaNacimiento { get; set; }

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public short Estatus { get; set; }

    public int IdUsuarioCrea { get; set; }

    public int? IdUsuarioModifica { get; set; }

    public int IdUsuario { get; set; }

    public int? IdPais { get; set; }

    public virtual PaisEntity? IdPaisNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioCreaNavigation { get; set; } = null!;

    public virtual UsuarioEntity? IdUsuarioModificaNavigation { get; set; }

    public virtual UsuarioEntity IdUsuarioNavigation { get; set; } = null!;
}
