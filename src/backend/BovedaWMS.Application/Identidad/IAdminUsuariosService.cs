using BovedaWMS.Application.Common;

namespace BovedaWMS.Application.Identidad;

public interface IAdminUsuariosService
{
    Task<UsuarioDto> CrearAsync(CrearUsuarioRequest request, Guid empresaActorId, CancellationToken ct = default);

    Task<PagedResult<UsuarioDto>> ListarAsync(
        Guid empresaActorId, string? search, int page, int pageSize, CancellationToken ct = default);

    Task DeshabilitarAsync(Guid usuarioId, Guid empresaActorId, CancellationToken ct = default);

    Task RestablecerPasswordAsync(Guid usuarioId, Guid empresaActorId, string nuevaPassword, CancellationToken ct = default);
}
