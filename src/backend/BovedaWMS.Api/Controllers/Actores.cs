using System.Security.Claims;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers;

/// <summary>
/// Resolución del actor (empresa, usuario y rol) desde la sesión,
/// igual en todos los controladores.
/// </summary>
internal static class Actores
{
    internal static Guid EmpresaActorId(ControllerBase controller) =>
        Guid.TryParse(controller.User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    internal static Guid UsuarioActorId(ControllerBase controller) =>
        Guid.TryParse(
            controller.User.FindFirstValue("sub") ?? controller.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id)
            ? id
            : throw new AuthException("SESION_INVALIDA", "Sesión sin usuario válido.", 401);

    internal static string ActorRol(ControllerBase controller) =>
        controller.User.FindFirstValue(ClaimTypes.Role) ?? Roles.Supervisor;
}
