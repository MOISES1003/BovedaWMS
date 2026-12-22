using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AlmacenEntidad = BovedaWMS.Domain.Almacen.Almacen;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class AlmacenConfiguration : IEntityTypeConfiguration<AlmacenEntidad>
{
    public void Configure(EntityTypeBuilder<AlmacenEntidad> builder)
    {
        builder.ToTable("almacenes");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(a => a.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Direccion).HasMaxLength(300).IsRequired();

        builder.HasIndex(a => new { a.EmpresaId, a.Codigo }).IsUnique();
        builder.HasOne(a => a.Empresa)
            .WithMany()
            .HasForeignKey(a => a.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
