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
        builder.Property(u => u.Codigo).HasMaxLength(30).IsRequired();

        builder.HasIndex(u => new { u.ZonaId, u.Codigo }).IsUnique();
        builder.HasOne(u => u.Zona)
            .WithMany(z => z.Ubicaciones)
            .HasForeignKey(u => u.ZonaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
