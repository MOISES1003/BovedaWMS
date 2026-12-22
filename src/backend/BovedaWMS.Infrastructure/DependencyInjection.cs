using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Application.Trazabilidad;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Almacen;
using BovedaWMS.Infrastructure.Catalogo;
using BovedaWMS.Infrastructure.Pedidos;
using BovedaWMS.Infrastructure.Persistencia;
using BovedaWMS.Infrastructure.Seguridad;
using BovedaWMS.Infrastructure.Trazabilidad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BovedaWMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Cadena real (Neon) llega por variable de entorno
        // ConnectionStrings__BovedaWMS; nunca se commitea (docs/development/).
        var connectionString = configuration.GetConnectionString("BovedaWMS")
            ?? "Host=localhost;Database=boveda_wms_dev";

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddDbContext<BovedaWMSDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Identity (AddIdentity) se registra en la Api: es el composition root
        // y el único proyecto con el framework web referenciado.
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddScoped<ISesionService, SesionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOnboardingService, OnboardingService>();
        services.AddScoped<IAdminUsuariosService, AdminUsuariosService>();
        services.AddScoped<IAlmacenService, AlmacenService>();
        services.AddScoped<ITaxonomiaService, TaxonomiaService>();
        services.AddScoped<IReferenciasAlmacen, ReferenciasAlmacen>();
        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IUnidadesMedidaService, UnidadesMedidaService>();
        services.AddScoped<IPedidosService, PedidosService>();
        services.AddScoped<ITrazabilidadService, TrazabilidadService>();

        return services;
    }
}
