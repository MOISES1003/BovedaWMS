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
        builder.Property(z => z.Nombre).HasMaxLength(200).IsRequired();

        builder.HasIndex(z => new { z.AlmacenId, z.Nombre }).IsUnique();
        builder.HasOne(z => z.Almacen)
            .WithMany(a => a.Zonas)
            .HasForeignKey(z => z.AlmacenId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
