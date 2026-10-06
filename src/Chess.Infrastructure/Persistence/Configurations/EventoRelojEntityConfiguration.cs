using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class EventoRelojEntityConfiguration : IEntityTypeConfiguration<EventoRelojEntity>
{
    public void Configure(EntityTypeBuilder<EventoRelojEntity> entity)
    {
        entity.ToTable("EventoReloj");
        entity.HasKey(e => e.Id).HasName("EventoReloj_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaEvento).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdRelojPartidaNavigation).WithMany(p => p.EventoReloj)
            .HasForeignKey(d => d.IdRelojPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoReloj_IdRelojPartida_fkey");

        entity.HasOne(d => d.IdTipoEventoRelojNavigation).WithMany(p => p.EventoReloj)
            .HasForeignKey(d => d.IdTipoEventoReloj)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoReloj_IdTipoEventoReloj_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EventoRelojIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoReloj_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.EventoRelojIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoReloj_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.EventoRelojIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("EventoReloj_IdUsuarioModifica_fkey");

    }
}
