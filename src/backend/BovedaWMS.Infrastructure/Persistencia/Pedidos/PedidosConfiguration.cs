using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Pedidos;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("clientes", t =>
            t.HasCheckConstraint("ck_clientes_tipo", "\"Tipo\" IN ('persona', 'empresa')"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Tipo).HasMaxLength(10).IsRequired();
        builder.Property(c => c.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(200);
        builder.Property(c => c.Telefono).HasMaxLength(30);
        builder.Property(c => c.Direccion).HasMaxLength(300);

        builder.HasOne(c => c.Empresa)
            .WithMany()
            .HasForeignKey(c => c.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("pedidos", t =>
        {
            t.HasCheckConstraint(
                "ck_pedidos_estado",
                "\"Estado\" IN ('Registrado', 'Validado', 'En preparación', 'Preparado', " +
                "'Asignado a transportista', 'Recogido', 'En ruta', 'Entregado', 'Cancelado', 'Devuelto')");
            t.HasCheckConstraint(
                "ck_pedidos_ventana",
                "\"VentanaEntregaInicio\" IS NULL OR \"VentanaEntregaFin\" IS NULL " +
                "OR \"VentanaEntregaFin\" >= \"VentanaEntregaInicio\"");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Numero).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Estado).HasMaxLength(40).IsRequired();
        builder.Property(p => p.DireccionEntrega).HasMaxLength(300).IsRequired();
        builder.Property(p => p.Notas).HasMaxLength(1000);
        builder.Property(p => p.MotivoCancelacion).HasMaxLength(500);

        builder.HasIndex(p => new { p.EmpresaId, p.Numero }).IsUnique();

        builder.HasOne(p => p.Empresa)
            .WithMany()
            .HasForeignKey(p => p.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Almacen)
            .WithMany()
            .HasForeignKey(p => p.AlmacenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Cliente)
            .WithMany()
            .HasForeignKey(p => p.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.CreadoPor)
            .WithMany()
            .HasForeignKey(p => p.CreadoPorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PedidoLineaConfiguration : IEntityTypeConfiguration<PedidoLinea>
{
    public void Configure(EntityTypeBuilder<PedidoLinea> builder)
    {
        builder.ToTable("pedido_lineas", t =>
            t.HasCheckConstraint("ck_pedido_lineas_cantidad", "\"Cantidad\" > 0"));
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Cantidad).HasPrecision(18, 3).IsRequired();

        // Un producto aparece una sola vez por pedido (el alta agrupa líneas repetidas).
        builder.HasIndex(l => new { l.PedidoId, l.ProductoId }).IsUnique();

        builder.HasOne(l => l.Pedido)
            .WithMany(p => p.Lineas)
            .HasForeignKey(l => l.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Producto)
            .WithMany()
            .HasForeignKey(l => l.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EventoTrazabilidadConfiguration : IEntityTypeConfiguration<EventoTrazabilidad>
{
    public void Configure(EntityTypeBuilder<EventoTrazabilidad> builder)
    {
        builder.ToTable("eventos_trazabilidad");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.EstadoAnterior).HasMaxLength(40);
        builder.Property(e => e.EstadoNuevo).HasMaxLength(40).IsRequired();
        builder.Property(e => e.ActorRol).HasMaxLength(30).IsRequired();
        builder.Property(e => e.Nota).HasMaxLength(1000);

        builder.HasIndex(e => new { e.PedidoId, e.CreadoEn });

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Pedido)
            .WithMany()
            .HasForeignKey(e => e.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Usuario)
            .WithMany()
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class IncidenciaConfiguration : IEntityTypeConfiguration<Incidencia>
{
    public void Configure(EntityTypeBuilder<Incidencia> builder)
    {
        builder.ToTable("incidencias", t =>
        {
            t.HasCheckConstraint(
                "ck_incidencias_estado",
                "\"Estado\" IN ('abierta', 'resuelta', 'cerrada')");
        });
        builder.HasKey(i => i.Id);
        // Columnas en snake_case (docs/architecture/modelo-de-datos.md).
        builder.Property(i => i.Id).HasColumnName("id");
        builder.Property(i => i.EmpresaId).HasColumnName("empresa_id");
        builder.Property(i => i.PedidoId).HasColumnName("pedido_id");
        builder.Property(i => i.Tipo).HasColumnName("tipo");
        builder.Property(i => i.Descripcion).HasColumnName("descripcion");
        builder.Property(i => i.Estado).HasColumnName("estado");
        builder.Property(i => i.Resolucion).HasColumnName("resolucion");
        builder.Property(i => i.CreadaPorId).HasColumnName("creada_por");
        builder.Property(i => i.CreadoEn).HasColumnName("creado_en");
        builder.Property(i => i.ResueltoPorId).HasColumnName("resuelto_por");
        builder.Property(i => i.ResueltoEn).HasColumnName("resuelto_en");
        builder.Property(i => i.CerradoPorId).HasColumnName("cerrado_por");
        builder.Property(i => i.CerradoEn).HasColumnName("cerrado_en");
        builder.Property(i => i.Tipo).HasMaxLength(50).IsRequired();
        builder.Property(i => i.Descripcion).HasMaxLength(1000).IsRequired();
        builder.Property(i => i.Estado).HasMaxLength(20).IsRequired();
        builder.Property(i => i.Resolucion).HasMaxLength(1000);

        builder.HasIndex(i => new { i.PedidoId, i.CreadoEn });

        builder.HasOne(i => i.Empresa)
            .WithMany()
            .HasForeignKey(i => i.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Pedido)
            .WithMany()
            .HasForeignKey(i => i.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.CreadaPor)
            .WithMany()
            .HasForeignKey(i => i.CreadaPorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ResueltoPor)
            .WithMany()
            .HasForeignKey(i => i.ResueltoPorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.CerradoPor)
            .WithMany()
            .HasForeignKey(i => i.CerradoPorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
