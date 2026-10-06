using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class TipoEventoPartidaEntityConfiguration : IEntityTypeConfiguration<TipoEventoPartidaEntity>
{
    public void Configure(EntityTypeBuilder<TipoEventoPartidaEntity> entity)
    {
        entity.ToTable("TipoEventoPartida");
        entity.HasKey(e => e.Id).HasName("TipoEventoPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "TipoEventoPartida_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.TipoEventoPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoEventoPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.TipoEventoPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoEventoPartida_IdUsuarioModifica_fkey");

    }
}
