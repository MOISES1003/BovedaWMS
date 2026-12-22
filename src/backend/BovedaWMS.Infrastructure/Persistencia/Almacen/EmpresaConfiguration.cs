using BovedaWMS.Domain.Almacen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("empresas");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Ruc).HasMaxLength(11).IsRequired();
        builder.Property(e => e.Direccion).HasMaxLength(300).IsRequired();
        builder.Property(e => e.Telefono).HasMaxLength(30);
        builder.Property(e => e.Email).HasMaxLength(200);
        builder.Property(e => e.MinutosInactividadSesion).HasDefaultValue(60);

        // RUC único: dos empresas no pueden compartir el mismo documento.
        builder.HasIndex(e => e.Ruc).IsUnique();
    }
}
