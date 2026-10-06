using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ModalidadPartidaEntityConfiguration : IEntityTypeConfiguration<ModalidadPartidaEntity>
{
    public void Configure(EntityTypeBuilder<ModalidadPartidaEntity> entity)
    {
        entity.ToTable("ModalidadPartida");
        entity.HasKey(e => e.Id).HasName("ModalidadPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "ModalidadPartida_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ModalidadPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ModalidadPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ModalidadPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ModalidadPartida_IdUsuarioModifica_fkey");

    }
}
