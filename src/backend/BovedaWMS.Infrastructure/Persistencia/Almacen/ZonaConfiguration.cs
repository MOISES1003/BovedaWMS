using BovedaWMS.Domain.Almacen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class ZonaConfiguration : IEntityTypeConfiguration<Zona>
{
    public void Configure(EntityTypeBuilder<Zona> builder)
    {
        builder.ToTable("zonas");
        builder.HasKey(z => z.Id);

        // Enmienda 2026-12-22: sin texto libre; referencia la taxonomía.
        builder.HasIndex(z => new { z.AlmacenId, z.TaxonomiaZonaId }).IsUnique();

        builder.HasOne(z => z.Almacen)
            .WithMany(a => a.Zonas)
            .HasForeignKey(z => z.AlmacenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(z => z.TaxonomiaZona)
            .WithMany(t => t.ZonasFisicas)
            .HasForeignKey(z => z.TaxonomiaZonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
