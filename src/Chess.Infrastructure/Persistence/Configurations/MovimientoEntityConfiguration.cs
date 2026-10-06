using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class MovimientoEntityConfiguration : IEntityTypeConfiguration<MovimientoEntity>
{
    public void Configure(EntityTypeBuilder<MovimientoEntity> entity)
    {
        entity.ToTable("Movimiento");
        entity.HasKey(e => e.Id).HasName("Movimiento_pkey");
        entity.Property(e => e.Id).UseIdentityByDefaultColumn();

        entity.HasIndex(e => new { e.IdPartida, e.Numero }, "Movimiento_IdPartida_Numero_idx").IsUnique();

        entity.Property(e => e.FEN).HasMaxLength(100);
        entity.Property(e => e.FechaCreacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaModificacion).HasColumnType("timestamp without time zone");
        entity.Property(e => e.FechaMovimiento).HasColumnType("timestamp without time zone");
        entity.Property(e => e.Notacion).HasMaxLength(20);

        entity.HasOne(d => d.IdCasillaDestinoNavigation).WithMany(p => p.MovimientoIdCasillaDestinoNavigation)
            .HasForeignKey(d => d.IdCasillaDestino)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdCasillaDestino_fkey");

        entity.HasOne(d => d.IdCasillaOrigenNavigation).WithMany(p => p.MovimientoIdCasillaOrigenNavigation)
            .HasForeignKey(d => d.IdCasillaOrigen)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdCasillaOrigen_fkey");

        entity.HasOne(d => d.IdColorPiezaNavigation).WithMany(p => p.Movimiento)
            .HasForeignKey(d => d.IdColorPieza)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdColorPieza_fkey");

        entity.HasOne(d => d.IdPartidaNavigation).WithMany(p => p.Movimiento)
            .HasForeignKey(d => d.IdPartida)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdPartida_fkey");

        entity.HasOne(d => d.IdTipoMovimientoNavigation).WithMany(p => p.Movimiento)
            .HasForeignKey(d => d.IdTipoMovimiento)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdTipoMovimiento_fkey");

        entity.HasOne(d => d.IdTipoPiezaPromocionNavigation).WithMany(p => p.Movimiento)
            .HasForeignKey(d => d.IdTipoPiezaPromocion)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdTipoPiezaPromocion_fkey");

        entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MovimientoIdUsuarioNavigation)
            .HasForeignKey(d => d.IdUsuario)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdUsuario_fkey");

        entity.HasOne(d => d.IdUsuarioCreaNavigation).WithMany(p => p.MovimientoIdUsuarioCreaNavigation)
            .HasForeignKey(d => d.IdUsuarioCrea)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdUsuarioCrea_fkey");

        entity.HasOne(d => d.IdUsuarioModificaNavigation).WithMany(p => p.MovimientoIdUsuarioModificaNavigation)
            .HasForeignKey(d => d.IdUsuarioModifica)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("Movimiento_IdUsuarioModifica_fkey");

    }
}
