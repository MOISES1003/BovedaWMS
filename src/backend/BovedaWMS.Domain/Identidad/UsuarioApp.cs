using BovedaWMS.Domain.Almacen;
using Microsoft.AspNetCore.Identity;

namespace BovedaWMS.Domain.Identidad;

/// <summary>Usuario del sistema sobre Identity. Los enlaces a Cliente/Transportista llegan en Fase 2.</summary>
public class UsuarioApp : IdentityUser<Guid>
{
    public required string NombreCompleto { get; set; }
    public Guid EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;
    public bool Activo { get; set; } = true;
}
