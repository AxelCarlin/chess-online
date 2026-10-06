using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ConfiguracionPartidaEntityConfiguration : IEntityTypeConfiguration<ConfiguracionPartidaEntity>
{
    public void Configure(EntityTypeBuilder<ConfiguracionPartidaEntity> entity)
    {
        entity.ToTable("ConfiguracionPartida");
        entity.HasKey(e => e.Id).HasName("ConfiguracionPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdModalidadTiempoNavigation).WithMany(p => p.ConfiguracionPartida)
            .HasForeignKey(d => d.IdModalidadTiempo)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ConfiguracionPartida_IdModalidadTiempo_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ConfiguracionPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ConfiguracionPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ConfiguracionPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ConfiguracionPartida_IdUsuarioModifica_fkey");

    }
}
