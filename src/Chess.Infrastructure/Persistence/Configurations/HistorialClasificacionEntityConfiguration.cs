using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class HistorialClasificacionEntityConfiguration : IEntityTypeConfiguration<HistorialClasificacionEntity>
{
    public void Configure(EntityTypeBuilder<HistorialClasificacionEntity> entity)
    {
        entity.ToTable("HistorialClasificacion");
        entity.HasKey(e => e.Id).HasName("HistorialClasificacion_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCambio).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.HistorialClasificacion)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("HistorialClasificacion_IdPartida_fkey");

        entity.HasOne(d => d.IdSistemaClasificacionNavigation).WithMany(p => p.HistorialClasificacion)
            .HasForeignKey(d => d.IdSistemaClasificacion)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("HistorialClasificacion_IdSistemaClasificacion_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.HistorialClasificacionIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("HistorialClasificacion_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.HistorialClasificacionIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("HistorialClasificacion_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.HistorialClasificacionIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("HistorialClasificacion_IdUsuarioModifica_fkey");

    }
}
