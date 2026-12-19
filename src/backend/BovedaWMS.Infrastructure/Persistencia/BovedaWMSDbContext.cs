using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Identidad;
using AlmacenEntidad = BovedaWMS.Domain.Almacen.Almacen;
using Microsoft.AspNetCore.Identity;
using RolesDelDominio = BovedaWMS.Domain.Identidad.Roles;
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
    public DbSet<SesionRefresco> SesionesRefresco => Set<SesionRefresco>();

    // Módulo Almacén (spec-002): Empresa ya se configuraba en spec-001.
    public DbSet<AlmacenEntidad> Almacenes => Set<AlmacenEntidad>();
    public DbSet<Zona> Zonas => Set<Zona>();
    public DbSet<Ubicacion> Ubicaciones => Set<Ubicacion>();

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

        // Roles del sistema (usuarios-y-roles.md), sembrados por la migración.
        modelBuilder.Entity<IdentityRole<Guid>>().HasData(
            CrearRol("22222222-2222-2222-2222-222222222201", RolesDelDominio.Administrador),
            CrearRol("22222222-2222-2222-2222-222222222202", RolesDelDominio.Supervisor),
            CrearRol("22222222-2222-2222-2222-222222222203", RolesDelDominio.Operario),
            CrearRol("22222222-2222-2222-2222-222222222204", RolesDelDominio.Cliente),
            CrearRol("22222222-2222-2222-2222-222222222205", RolesDelDominio.Transportista));

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BovedaWMSDbContext).Assembly);
    }

    private static IdentityRole<Guid> CrearRol(string id, string nombre) => new(nombre)
    {
        Id = Guid.Parse(id),
        NormalizedName = nombre.ToUpperInvariant(),
        ConcurrencyStamp = Guid.Parse(id).ToString(),
    };
}
