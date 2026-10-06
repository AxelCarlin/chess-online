using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class PartidaEntityConfiguration : IEntityTypeConfiguration<PartidaEntity>
{
    public void Configure(EntityTypeBuilder<PartidaEntity> entity)
    {
        entity.ToTable("Partida");
        entity.HasKey(e => e.Id).HasName("Partida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Codigo, "Partida_Codigo_key").IsUnique();

        entity.Property(e => e.Codigo).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaFin).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaInicio).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdConfiguracionPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdConfiguracionPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdConfiguracionPartida_fkey");

        entity.HasOne(d => d.IdEstadoPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdEstadoPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdEstadoPartida_fkey");

        entity.HasOne(d => d.IdModalidadPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdModalidadPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdModalidadPartida_fkey");

        entity.HasOne(d => d.IdMotivoFinalizacionPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdMotivoFinalizacionPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdMotivoFinalizacionPartida_fkey");

        entity.HasOne(d => d.IdResultadoPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdResultadoPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdResultadoPartida_fkey");

        entity.HasOne(d => d.IdTipoPartidaNavigation).WithMany(p => p.Partida)
            .HasForeignKey(d => d.IdTipoPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdTipoPartida_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.PartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.PartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Partida_IdUsuarioModifica_fkey");

    }
}
