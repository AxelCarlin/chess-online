using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class TipoPiezaEntityConfiguration : IEntityTypeConfiguration<TipoPiezaEntity>
{
    public void Configure(EntityTypeBuilder<TipoPiezaEntity> entity)
    {
        entity.ToTable("TipoPieza");
        entity.HasKey(e => e.Id).HasName("TipoPieza_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "TipoPieza_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(30);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.TipoPiezaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoPieza_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.TipoPiezaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoPieza_IdUsuarioModifica_fkey");

    }
}
