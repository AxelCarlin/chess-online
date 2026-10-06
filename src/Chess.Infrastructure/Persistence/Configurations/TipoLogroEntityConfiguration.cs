using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class TipoLogroEntityConfiguration : IEntityTypeConfiguration<TipoLogroEntity>
{
    public void Configure(EntityTypeBuilder<TipoLogroEntity> entity)
    {
        entity.ToTable("TipoLogro");
        entity.HasKey(e => e.Id).HasName("TipoLogro_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "TipoLogro_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.TipoLogroIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoLogro_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.TipoLogroIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("TipoLogro_IdUsuarioModifica_fkey");

    }
}
