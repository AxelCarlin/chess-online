using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class EmparejamientoEntityConfiguration : IEntityTypeConfiguration<EmparejamientoEntity>
{
    public void Configure(EntityTypeBuilder<EmparejamientoEntity> entity)
    {
        entity.ToTable("Emparejamiento");
        entity.HasKey(e => e.Id).HasName("Emparejamiento_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaEmparejamiento).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.Emparejamiento)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Emparejamiento_IdPartida_fkey");

        entity.HasOne(d => d.IdSolicitudEmparejamiento1Navigation).WithMany(p => p.EmparejamientoIdSolicitudEmparejamiento1Navigation)
            .HasForeignKey(d => d.IdSolicitudEmparejamiento1)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Emparejamiento_IdSolicitudEmparejamiento1_fkey");

        entity.HasOne(d => d.IdSolicitudEmparejamiento2Navigation).WithMany(p => p.EmparejamientoIdSolicitudEmparejamiento2Navigation)
            .HasForeignKey(d => d.IdSolicitudEmparejamiento2)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Emparejamiento_IdSolicitudEmparejamiento2_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.EmparejamientoIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Emparejamiento_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.EmparejamientoIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Emparejamiento_IdUsuarioModifica_fkey");

    }
}
