using BovedaWMS.Domain.Almacen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Almacen;

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    /// <summary>Id fijo de la empresa inicial (la primera migración la siembra).</summary>
    public static readonly Guid EmpresaPrincipalId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("empresas");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Nombre).HasMaxLength(200).IsRequired();

        builder.HasData(new Empresa
        {
            Id = EmpresaPrincipalId,
            Nombre = "Empresa Principal",
            Activo = true,
            CreadoEn = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ActualizadoEn = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        });
    }
}
