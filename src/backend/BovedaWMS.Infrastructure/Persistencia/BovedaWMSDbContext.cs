using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using AlmacenEntidad = BovedaWMS.Domain.Almacen.Almacen;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Persistencia;

/// <summary>
/// Contexto único del monolito (una sola base PostgreSQL).
/// Tablas Identity renombradas a español snake_case; las entidades de negocio
/// llegan por spec con su <c>IEntityTypeConfiguration&lt;T&gt;</c> en
/// Persistencia/&lt;Modulo&gt;/ (modelo-de-datos.md).
/// </summary>
public class BovedaWMSDbContext(DbContextOptions<BovedaWMSDbContext> options)
    : IdentityDbContext<UsuarioApp, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<SesionUsuario> SesionesUsuario => Set<SesionUsuario>();
    public DbSet<SesionToken> SesionesToken => Set<SesionToken>();

    // Módulo Almacén (spec-002): Empresa ya se configuraba en spec-001.
    public DbSet<AlmacenEntidad> Almacenes => Set<AlmacenEntidad>();
    public DbSet<Zona> Zonas => Set<Zona>();
    public DbSet<Ubicacion> Ubicaciones => Set<Ubicacion>();
    public DbSet<TaxonomiaZona> TaxonomiaZonas => Set<TaxonomiaZona>();
    public DbSet<TaxonomiaPunto> TaxonomiaPuntos => Set<TaxonomiaPunto>();
    public DbSet<TaxonomiaZonaPunto> TaxonomiaZonaPuntos => Set<TaxonomiaZonaPunto>();

    // Módulo Catálogo (spec-003) + unidades de medida (ADR-0009).
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<EmpresaUnidadMedida> EmpresasUnidadesMedida => Set<EmpresaUnidadMedida>();

    // Módulos Pedidos y Trazabilidad (spec-004).
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<PedidoLinea> PedidoLineas => Set<PedidoLinea>();
    public DbSet<EventoTrazabilidad> EventosTrazabilidad => Set<EventoTrazabilidad>();
    public DbSet<Incidencia> Incidencias => Set<Incidencia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tablas de Identity en español (snake_case), como el resto del modelo.
        modelBuilder.Entity<UsuarioApp>().ToTable("usuarios");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("usuarios_roles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("usuario_reclamaciones");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("rol_reclamaciones");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("usuario_logins");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("usuario_tokens");

        // Los roles NO se siembran por migración ni con ids fijos: RolSeeder
        // los garantiza al arranque por nombre, con UUID generados (ADR-0006).

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BovedaWMSDbContext).Assembly);
    }
}
