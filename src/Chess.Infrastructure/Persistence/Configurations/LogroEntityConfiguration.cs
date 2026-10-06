using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class LogroEntityConfiguration : IEntityTypeConfiguration<LogroEntity>
{
    public void Configure(EntityTypeBuilder<LogroEntity> entity)
    {
        entity.ToTable("Logro");
        entity.HasKey(e => e.Id).HasName("Logro_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.Descripcion).HasMaxLength(150);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdTipoLogroNavigation).WithMany(p => p.Logro)
            .HasForeignKey(d => d.IdTipoLogro)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Logro_IdTipoLogro_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.LogroIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Logro_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.LogroIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Logro_IdUsuarioModifica_fkey");

    }
}
