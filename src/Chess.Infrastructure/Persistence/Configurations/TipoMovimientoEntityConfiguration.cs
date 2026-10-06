using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class TipoMovimientoEntityConfiguration : IEntityTypeConfiguration<TipoMovimientoEntity>
{
    public void Configure(EntityTypeBuilder<TipoMovimientoEntity> entity)
    {
        entity.ToTable("TipoMovimiento");
        entity.HasKey(e => e.Id).HasName("TipoMovimiento_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "TipoMovimiento_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.TipoMovimientoIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoMovimiento_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.TipoMovimientoIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoMovimiento_IdUsuarioModifica_fkey");

    }
}
