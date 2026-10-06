using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class UsuarioEntityConfiguration : IEntityTypeConfiguration<UsuarioEntity>
{
    public void Configure(EntityTypeBuilder<UsuarioEntity> entity)
    {
        entity.ToTable("Usuario");
        entity.HasKey(e => e.Id).HasName("Usuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Correo, "Usuario_Correo_key").IsUnique();

        entity.Property(e => e.ContrasenaHash).HasMaxLength(255);
        entity.Property(e => e.Correo).HasMaxLength(150);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.Nombre).HasMaxLength(100);

        entity.HasOne(d => d.IdEstadoUsuarioNavigation).WithMany(p => p.Usuario)
            .HasForeignKey(d => d.IdEstadoUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Usuario_IdEstadoUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.InverseIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Usuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.InverseIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Usuario_IdUsuarioModifica_fkey");

    }
}
