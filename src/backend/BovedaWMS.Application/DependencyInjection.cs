using Microsoft.Extensions.DependencyInjection;

namespace BovedaWMS.Application;

/// <summary>Registro de servicios de aplicación por módulo (se pobla por spec).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Sin servicios todavía: cada módulo registra los suyos al implementarse
        // (Identidad en spec-001, Almacén en spec-002, etc.).
        return services;
    }
}
