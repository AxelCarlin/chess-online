using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class MotivoFinalizacionPartidaEntityConfiguration : IEntityTypeConfiguration<MotivoFinalizacionPartidaEntity>
{
    public void Configure(EntityTypeBuilder<MotivoFinalizacionPartidaEntity> entity)
    {
        entity.ToTable("MotivoFinalizacionPartida");
        entity.HasKey(e => e.Id).HasName("MotivoFinalizacionPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "MotivoFinalizacionPartida_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(100);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.MotivoFinalizacionPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("MotivoFinalizacionPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.MotivoFinalizacionPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("MotivoFinalizacionPartida_IdUsuarioModifica_fkey");

    }
}
