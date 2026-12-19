using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>Administración de usuarios por el Administrador (spec-001 CA-08). Siempre acotado a su empresa (R-12).</summary>
public class AdminUsuariosService(
    UserManager<UsuarioApp> userManager,
    IRefreshTokenService refreshTokenService,
    BovedaWMSDbContext db) : IAdminUsuariosService
{
    public async Task<UsuarioDto> CrearAsync(
        CrearUsuarioRequest request, Guid empresaActorId, CancellationToken ct = default)
    {
        if (!Roles.Todos.Contains(request.Rol))
            throw new AuthException("ROL_INVALIDO", $"Rol no reconocido: {request.Rol}", 400);

        if (request.EmpresaId is { } empresaDistinta && empresaDistinta != empresaActorId)
            throw new AuthException("EMPRESA_DISTINTA", "Un Administrador solo crea usuarios en su empresa.", 403);

        if (await userManager.FindByEmailAsync(request.Email) is not null)
            throw new AuthException("EMAIL_DUPLICADO", "Ya existe una cuenta con este correo.", 409);

        var user = new UsuarioApp
        {
            UserName = request.Email,
            Email = request.Email,
            NombreCompleto = request.NombreCompleto,
            EmpresaId = empresaActorId,
            Activo = true,
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new AuthException(
                "USUARIO_INVALIDO",
                string.Join(" ", createResult.Errors.Select(e => e.Description)),
                400);
        }

        await userManager.AddToRoleAsync(user, request.Rol);
        return await MapDtoAsync(user);
    }

    public async Task<PagedResult<UsuarioDto>> ListarAsync(
        Guid empresaActorId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Users
            .AsNoTracking()
            .Where(u => u.EmpresaId == empresaActorId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.NombreCompleto.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderBy(u => u.NombreCompleto)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = new List<UsuarioDto>();
        foreach (var user in users)
            items.Add(await MapDtoAsync(user));

        return new PagedResult<UsuarioDto>(items, total, page, pageSize);
    }

    public async Task DeshabilitarAsync(Guid usuarioId, Guid empresaActorId, CancellationToken ct = default)
    {
        var user = await FindInEmpresaAsync(usuarioId, empresaActorId, ct);
        user.Activo = false;
        await userManager.UpdateAsync(user);
        await refreshTokenService.RevocarTodosAsync(user.Id, ct);
    }

    public async Task RestablecerPasswordAsync(
        Guid usuarioId, Guid empresaActorId, string nuevaPassword, CancellationToken ct = default)
    {
        var user = await FindInEmpresaAsync(usuarioId, empresaActorId, ct);

        await userManager.RemovePasswordAsync(user);
        var result = await userManager.AddPasswordAsync(user, nuevaPassword);
        if (!result.Succeeded)
        {
            throw new AuthException(
                "PASSWORD_INVALIDA",
                string.Join(" ", result.Errors.Select(e => e.Description)),
                400);
        }

        await refreshTokenService.RevocarTodosAsync(user.Id, ct);
    }

    private async Task<UsuarioApp> FindInEmpresaAsync(Guid usuarioId, Guid empresaActorId, CancellationToken ct)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == usuarioId && u.EmpresaId == empresaActorId, ct);
        return user ?? throw new AuthException("NO_ENCONTRADO", "Usuario no encontrado en tu empresa.", 404);
    }

    private async Task<UsuarioDto> MapDtoAsync(UsuarioApp user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UsuarioDto(
            user.Id,
            user.NombreCompleto,
            user.Email ?? user.UserName ?? string.Empty,
            user.EmpresaId,
            roles.ToList(),
            user.Activo);
    }
}
