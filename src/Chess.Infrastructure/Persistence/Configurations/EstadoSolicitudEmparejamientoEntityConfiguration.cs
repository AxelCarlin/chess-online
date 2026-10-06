using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class EstadoSolicitudEmparejamientoEntityConfiguration : IEntityTypeConfiguration<EstadoSolicitudEmparejamientoEntity>
{
    public void Configure(EntityTypeBuilder<EstadoSolicitudEmparejamientoEntity> entity)
    {
        entity.ToTable("EstadoSolicitudEmparejamiento");
        entity.HasKey(e => e.Id).HasName("EstadoSolicitudEmparejamiento_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Descripcion, "EstadoSolicitudEmparejamiento_Descripcion_key").IsUnique();

        entity.Property(e => e.Descripcion).HasMaxLength(50);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.EstadoSolicitudEmparejamientoIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EstadoSolicitudEmparejamiento_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.EstadoSolicitudEmparejamientoIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EstadoSolicitudEmparejamiento_IdUsuarioModifica_fkey");

    }
}
