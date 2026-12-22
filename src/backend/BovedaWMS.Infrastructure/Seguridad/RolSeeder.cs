using BovedaWMS.Domain.Comun;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Identity;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>
/// Garantiza el catálogo de roles al arranque (usuarios-y-roles.md). Es el
/// único dato que el sistema crea solo: sin semillas de negocio y con ids
/// generados (UUID v7), nunca fijos (ADR-0006).
/// </summary>
public static class RolSeeder
{
    public static async Task AsegurarAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var nombre in Roles.Todos)
        {
            if (await roleManager.RoleExistsAsync(nombre)) continue;

            var rol = new IdentityRole<Guid>(nombre) { Id = Identificador.Nuevo() };
            var resultado = await roleManager.CreateAsync(rol);
            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear el rol «{nombre}»: " +
                    string.Join(" ", resultado.Errors.Select(e => e.Description)));
            }
        }
    }
}
