using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class ParticipantePartidaEntityConfiguration : IEntityTypeConfiguration<ParticipantePartidaEntity>
{
    public void Configure(EntityTypeBuilder<ParticipantePartidaEntity> entity)
    {
        entity.ToTable("ParticipantePartida");
        entity.HasKey(e => e.Id).HasName("ParticipantePartida_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => new { e.IdPartida, e.IdColorPieza }, "ParticipantePartida_IdPartida_IdColorPieza_idx").IsUnique();

        entity.HasIndex(e => new { e.IdPartida, e.IdUsuario }, "ParticipantePartida_IdPartida_IdUsuario_idx").IsUnique();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdColorPiezaNavigation).WithMany(p => p.ParticipantePartida)
            .HasForeignKey(d => d.IdColorPieza)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ParticipantePartida_IdColorPieza_fkey");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.ParticipantePartida)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ParticipantePartida_IdPartida_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ParticipantePartidaIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ParticipantePartida_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.ParticipantePartidaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ParticipantePartida_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.ParticipantePartidaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("ParticipantePartida_IdUsuarioModifica_fkey");

    }
}
