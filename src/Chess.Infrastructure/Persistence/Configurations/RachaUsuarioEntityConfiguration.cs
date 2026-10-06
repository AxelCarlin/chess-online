using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class RachaUsuarioEntityConfiguration : IEntityTypeConfiguration<RachaUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<RachaUsuarioEntity> entity)
    {
        entity.ToTable("RachaUsuario");
        entity.HasKey(e => e.Id).HasName("RachaUsuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaFin).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaInicio).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdTipoRachaNavigation).WithMany(p => p.RachaUsuario)
            .HasForeignKey(d => d.IdTipoRacha)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RachaUsuario_IdTipoRacha_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.RachaUsuarioIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RachaUsuario_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.RachaUsuarioIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RachaUsuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.RachaUsuarioIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RachaUsuario_IdUsuarioModifica_fkey");

    }
}
