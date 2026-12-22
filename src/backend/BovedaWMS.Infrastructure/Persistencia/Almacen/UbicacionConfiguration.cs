using BovedaWMS.Domain.Almacen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class UbicacionConfiguration : IEntityTypeConfiguration<Ubicacion>
{
    public void Configure(EntityTypeBuilder<Ubicacion> builder)
    {
        builder.ToTable("ubicaciones");
        builder.HasKey(u => u.Id);

        // Enmienda 2026-12-22: sin texto libre; referencia un punto de taxonomía.
        builder.HasIndex(u => new { u.ZonaId, u.TaxonomiaPuntoId }).IsUnique();

        builder.HasOne(u => u.Zona)
            .WithMany(z => z.Ubicaciones)
            .HasForeignKey(u => u.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(u => u.TaxonomiaPunto)
            .WithMany()
            .HasForeignKey(u => u.TaxonomiaPuntoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
