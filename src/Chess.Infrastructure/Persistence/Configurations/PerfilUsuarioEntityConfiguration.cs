using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class PerfilUsuarioEntityConfiguration : IEntityTypeConfiguration<PerfilUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<PerfilUsuarioEntity> entity)
    {
        entity.ToTable("PerfilUsuario");
        entity.HasKey(e => e.Id).HasName("PerfilUsuario_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => e.NombreUsuario, "PerfilUsuario_NombreUsuario_key").IsUnique();

        entity.Property(e => e.Biografia).HasMaxLength(500);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaNacimiento).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FotoPerfil).HasMaxLength(500);
        entity.Property(e => e.NombreUsuario).HasMaxLength(50);

        entity.HasOne(d => d.IdPaisNavigation).WithMany(p => p.PerfilUsuario)
            .HasForeignKey(d => d.IdPais)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("PerfilUsuario_IdPais_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.PerfilUsuarioIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("PerfilUsuario_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.PerfilUsuarioIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("PerfilUsuario_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.PerfilUsuarioIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("PerfilUsuario_IdUsuarioModifica_fkey");

    }
}
