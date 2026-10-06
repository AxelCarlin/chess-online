using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class RelojPartidaEntityConfiguration : IEntityTypeConfiguration<RelojPartidaEntity>
{
    public void Configure(EntityTypeBuilder<RelojPartidaEntity> entity)
    {
        entity.ToTable("RelojPartida");
        entity.HasKey(e => e.Id).HasName("RelojPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.RelojPartida)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RelojPartida_IdPartida_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.RelojPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RelojPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.RelojPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RelojPartida_IdUsuarioModifica_fkey");

    }
}
