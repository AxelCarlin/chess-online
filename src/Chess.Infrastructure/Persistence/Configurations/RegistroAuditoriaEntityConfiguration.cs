using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class RegistroAuditoriaEntityConfiguration : IEntityTypeConfiguration<RegistroAuditoriaEntity>
{
    public void Configure(EntityTypeBuilder<RegistroAuditoriaEntity> entity)
    {
        entity.ToTable("RegistroAuditoria");
        entity.HasKey(e => e.Id).HasName("RegistroAuditoria_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.Property(e => e.Accion).HasMaxLength(50);
        entity.Property(e => e.Entidad).HasMaxLength(100);
        entity.Property(e => e.FechaAccion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.RegistroAuditoriaIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RegistroAuditoria_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.RegistroAuditoriaIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RegistroAuditoria_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.RegistroAuditoriaIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("RegistroAuditoria_IdUsuarioModifica_fkey");

    }
}
