using BovedaWMS.Domain.Catalogo;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Catalogo;

public class UnidadMedidaConfiguration : IEntityTypeConfiguration<UnidadMedida>
{
    public void Configure(EntityTypeBuilder<UnidadMedida> builder)
    {
        builder.ToTable("unidades_medida");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(u => u.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(u => u.CantidadMinimaSugerida).HasPrecision(18, 3).IsRequired();
        builder.Property(u => u.IncrementoSugerido).HasPrecision(18, 3).IsRequired();

        builder.HasIndex(u => u.Codigo).IsUnique();
    }
}

public class EmpresaUnidadMedidaConfiguration : IEntityTypeConfiguration<EmpresaUnidadMedida>
{
    public void Configure(EntityTypeBuilder<EmpresaUnidadMedida> builder)
    {
        builder.ToTable("empresa_unidades_medida");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.CantidadMinima).HasPrecision(18, 3).IsRequired();
        builder.Property(e => e.Incremento).HasPrecision(18, 3).IsRequired();

        builder.HasIndex(e => new { e.EmpresaId, e.UnidadMedidaId }).IsUnique();

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UnidadMedida)
            .WithMany()
            .HasForeignKey(e => e.UnidadMedidaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("productos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Sku).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(500);
        builder.Property(p => p.CodigoBarras).HasMaxLength(50);

        // SKU único por empresa (spec-003, CA-02).
        builder.HasIndex(p => new { p.EmpresaId, p.Sku }).IsUnique();

        builder.HasOne(p => p.Empresa)
            .WithMany()
            .HasForeignKey(p => p.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enmienda 2026-12-22 (ADR-0009): unidad de medida desde el maestro global.
        builder.HasOne(p => p.UnidadMedida)
            .WithMany()
            .HasForeignKey(p => p.UnidadMedidaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class LoteConfiguration : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> builder)
    {
        builder.ToTable("lotes");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Codigo).HasMaxLength(50).IsRequired();

        // Código único por producto y empresa (spec-003).
        builder.HasIndex(l => new { l.EmpresaId, l.ProductoId, l.Codigo }).IsUnique();

        builder.HasOne(l => l.Empresa)
            .WithMany()
            .HasForeignKey(l => l.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Producto)
            .WithMany(p => p.Lotes)
            .HasForeignKey(l => l.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
