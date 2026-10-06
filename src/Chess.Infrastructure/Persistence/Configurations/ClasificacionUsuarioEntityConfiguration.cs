using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ClasificacionUsuarioEntityConfiguration : IEntityTypeConfiguration<ClasificacionUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<ClasificacionUsuarioEntity> entity)
    {
        entity.ToTable("ClasificacionUsuario");
        entity.HasKey(e => e.Id).HasName("ClasificacionUsuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => new { e.IdUsuario, e.IdSistemaClasificacion }, "ClasificacionUsuario_IdUsuario_IdSistemaClasificacion_idx").IsUnique();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdSistemaClasificacionNavigation).WithMany(p => p.ClasificacionUsuario)
            .HasForeignKey(d => d.IdSistemaClasificacion)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ClasificacionUsuario_IdSistemaClasificacion_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ClasificacionUsuarioIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ClasificacionUsuario_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ClasificacionUsuarioIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ClasificacionUsuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ClasificacionUsuarioIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ClasificacionUsuario_IdUsuarioModifica_fkey");

    }
}
