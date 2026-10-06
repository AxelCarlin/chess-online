using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class EventoPartidaEntityConfiguration : IEntityTypeConfiguration<EventoPartidaEntity>
{
    public void Configure(EntityTypeBuilder<EventoPartidaEntity> entity)
    {
        entity.ToTable("EventoPartida");
        entity.HasKey(e => e.Id).HasName("EventoPartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.Descripcion).HasMaxLength(500);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaEvento).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.EventoPartida)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoPartida_IdPartida_fkey");

        entity.HasOne(d => d.IdTipoEventoPartidaNavigation).WithMany(p => p.EventoPartida)
            .HasForeignKey(d => d.IdTipoEventoPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoPartida_IdTipoEventoPartida_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EventoPartidaIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoPartida_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.EventoPartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoPartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.EventoPartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoPartida_IdUsuarioModifica_fkey");

    }
}
