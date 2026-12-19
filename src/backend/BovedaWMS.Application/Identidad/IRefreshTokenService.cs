using BovedaWMS.Domain.Identidad;

namespace BovedaWMS.Application.Identidad;

public record RotacionRefresco(SesionRefresco NuevaSesion, string RawNuevo);

public interface IRefreshTokenService
{
    Task<(SesionRefresco Sesion, string Raw)> CrearAsync(Guid usuarioId, Guid empresaId, CancellationToken ct = default);

    /// <summary>Rota un refresh válido. Si llega uno ya rotado (posible robo), revoca la cadena completa.</summary>
    Task<RotacionRefresco> RotarAsync(string raw, CancellationToken ct = default);

    Task RevocarPorRawAsync(string? raw, CancellationToken ct = default);
    Task RevocarTodosAsync(Guid usuarioId, CancellationToken ct = default);
}
