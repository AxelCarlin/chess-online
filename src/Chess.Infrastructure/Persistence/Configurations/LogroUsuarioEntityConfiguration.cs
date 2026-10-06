using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class LogroUsuarioEntityConfiguration : IEntityTypeConfiguration<LogroUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<LogroUsuarioEntity> entity)
    {
        entity.ToTable("LogroUsuario");
        entity.HasKey(e => e.Id).HasName("LogroUsuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => new { e.IdUsuario, e.IdLogro }, "LogroUsuario_IdUsuario_IdLogro_idx").IsUnique();

        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaObtencion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdLogroNavigation).WithMany(p => p.LogroUsuario)
            .HasForeignKey(d => d.IdLogro)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("LogroUsuario_IdLogro_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.LogroUsuarioIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("LogroUsuario_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.LogroUsuarioIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("LogroUsuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.LogroUsuarioIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("LogroUsuario_IdUsuarioModifica_fkey");

    }
}
