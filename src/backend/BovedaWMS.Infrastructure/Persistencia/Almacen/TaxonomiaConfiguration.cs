using BovedaWMS.Domain.Almacen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class TaxonomiaZonaConfiguration : IEntityTypeConfiguration<TaxonomiaZona>
{
    public void Configure(EntityTypeBuilder<TaxonomiaZona> builder)
    {
        builder.ToTable("taxonomia_zonas");
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Nombre).HasMaxLength(200).IsRequired();

        // Unicidad por empresa; el servicio compara sin distinguir mayúsculas.
        builder.HasIndex(z => new { z.EmpresaId, z.Nombre }).IsUnique();

        builder.HasOne(z => z.Empresa)
            .WithMany()
            .HasForeignKey(z => z.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TaxonomiaPuntoConfiguration : IEntityTypeConfiguration<TaxonomiaPunto>
{
    public void Configure(EntityTypeBuilder<TaxonomiaPunto> builder)
    {
        builder.ToTable("taxonomia_puntos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Nombre).HasMaxLength(200);

        builder.HasIndex(p => new { p.EmpresaId, p.Codigo }).IsUnique();

        builder.HasOne(p => p.Empresa)
            .WithMany()
            .HasForeignKey(p => p.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TaxonomiaZonaPuntoConfiguration : IEntityTypeConfiguration<TaxonomiaZonaPunto>
{
    public void Configure(EntityTypeBuilder<TaxonomiaZonaPunto> builder)
    {
        builder.ToTable("taxonomia_zona_puntos");
        builder.HasKey(zp => new { zp.TaxonomiaZonaId, zp.TaxonomiaPuntoId });

        builder.HasOne(zp => zp.TaxonomiaZona)
            .WithMany(z => z.ZonaPuntos)
            .HasForeignKey(zp => zp.TaxonomiaZonaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(zp => zp.TaxonomiaPunto)
            .WithMany(p => p.ZonaPuntos)
            .HasForeignKey(zp => zp.TaxonomiaPuntoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
