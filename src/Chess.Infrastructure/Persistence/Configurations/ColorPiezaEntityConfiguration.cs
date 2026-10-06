using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ColorPiezaEntityConfiguration : IEntityTypeConfiguration<ColorPiezaEntity>
{
    public void Configure(EntityTypeBuilder<ColorPiezaEntity> entity)
    {
        entity.ToTable("ColorPieza");
        entity.HasKey(e => e.Id).HasName("ColorPieza_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "ColorPieza_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(20);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ColorPiezaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ColorPieza_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ColorPiezaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ColorPieza_IdUsuarioModifica_fkey");

    }
}
