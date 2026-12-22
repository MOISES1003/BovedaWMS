using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Identity;

namespace BovedaWMS.Api.Seguridad;

/// <summary>
/// Garantiza el catálogo de roles al arrancar la API (no en diseño/migraciones,
/// donde las tablas pueden no existir todavía). Así el único dato que el
/// sistema crea solo son los roles, por nombre y con UUID generados (ADR-0006).
/// </summary>
public class RolSeederHostedService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await RolSeeder.AsegurarAsync(roleManager);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
