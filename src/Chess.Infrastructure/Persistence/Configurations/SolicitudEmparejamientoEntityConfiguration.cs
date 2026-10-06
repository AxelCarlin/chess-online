using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class SolicitudEmparejamientoEntityConfiguration : IEntityTypeConfiguration<SolicitudEmparejamientoEntity>
{
    public void Configure(EntityTypeBuilder<SolicitudEmparejamientoEntity> entity)
    {
        entity.ToTable("SolicitudEmparejamiento");
        entity.HasKey(e => e.Id).HasName("SolicitudEmparejamiento_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaAtencion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaSolicitud).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdConfiguracionPartidaNavigation).WithMany(p => p.SolicitudEmparejamiento)
            .HasForeignKey(d => d.IdConfiguracionPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdConfiguracionPartida_fkey");

        entity.HasOne(d => d.IdEstadoSolicitudEmparejamientoNavigation).WithMany(p => p.SolicitudEmparejamiento)
            .HasForeignKey(d => d.IdEstadoSolicitudEmparejamiento)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdEstadoSolicitudEmparejamiento_fkey");

        entity.HasOne(d => d.IdModalidadPartidaNavigation).WithMany(p => p.SolicitudEmparejamiento)
            .HasForeignKey(d => d.IdModalidadPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdModalidadPartida_fkey");

        entity.HasOne(d => d.IdTipoPartidaNavigation).WithMany(p => p.SolicitudEmparejamiento)
            .HasForeignKey(d => d.IdTipoPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdTipoPartida_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SolicitudEmparejamientoIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.SolicitudEmparejamientoIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.SolicitudEmparejamientoIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SolicitudEmparejamiento_IdUsuarioModifica_fkey");

    }
}
