namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Almacén de una empresa (spec-002). Baja lógica con <c>Activo</c>:
/// nunca se borra si otros datos lo referencian (modelo-de-datos.md).
/// </summary>
public class Almacen
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Zona> Zonas { get; set; } = [];
}
