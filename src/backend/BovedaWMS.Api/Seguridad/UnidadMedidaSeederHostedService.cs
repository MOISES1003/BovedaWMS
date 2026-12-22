using BovedaWMS.Infrastructure.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;

namespace BovedaWMS.Api.Seguridad;

/// <summary>
/// Garantiza el catálogo maestro global de unidades de medida al arrancar la
/// API (ADR-0009), ampliando la garantía de arranque de ADR-0006 (roles +
/// unidades maestras). No se ejecuta en diseño/migraciones.
/// </summary>
public class UnidadMedidaSeederHostedService(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();
        await UnidadMedidaCatalogo.AsegurarAsync(db, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
