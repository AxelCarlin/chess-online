using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ResultadoPartidaEntityConfiguration : IEntityTypeConfiguration<ResultadoPartidaEntity>
{
    public void Configure(EntityTypeBuilder<ResultadoPartidaEntity> entity)
    {
        entity.ToTable("ResultadoPartida");
        entity.HasKey(e => e.Id).HasName("ResultadoPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "ResultadoPartida_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ResultadoPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ResultadoPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ResultadoPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ResultadoPartida_IdUsuarioModifica_fkey");

    }
}
