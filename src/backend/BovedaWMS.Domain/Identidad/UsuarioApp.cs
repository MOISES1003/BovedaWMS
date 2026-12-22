using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Comun;
using Microsoft.AspNetCore.Identity;

namespace BovedaWMS.Domain.Identidad;

/// <summary>
/// Usuario del sistema sobre Identity. Nace sin empresa: el Administrador la
/// registra en el onboarding (ADR-0006). Los enlaces a Cliente/Transportista
/// llegan en Fase 2.
/// </summary>
public class UsuarioApp : IdentityUser<Guid>
{
    public UsuarioApp() => Id = Identificador.Nuevo();

    public required string NombreCompleto { get; set; }
    public Guid? EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }
    public bool Activo { get; set; } = true;
}
