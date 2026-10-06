using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class SesionUsuarioEntityConfiguration : IEntityTypeConfiguration<SesionUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<SesionUsuarioEntity> entity)
    {
        entity.ToTable("SesionUsuario");
        entity.HasKey(e => e.Id).HasName("SesionUsuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.Token, "SesionUsuario_Token_key").IsUnique();

        entity.Property(e => e.AgenteUsuario).HasMaxLength(500);
        entity.Property(e => e.DireccionIp).HasMaxLength(45);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaExpiracion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaInicio).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaUltimaActividad).HasColumnType("timestamp without time zone");
        entity.Property(e => e.Token).HasMaxLength(500);

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SesionUsuarioIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SesionUsuario_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.SesionUsuarioIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SesionUsuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.SesionUsuarioIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("SesionUsuario_IdUsuarioModifica_fkey");

    }
}
