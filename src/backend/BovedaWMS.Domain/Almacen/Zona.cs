namespace BovedaWMS.Domain.Almacen;

/// <summary>Zona dentro de un almacén (spec-002). Al crear un almacén se siembra la zona «General».</summary>
public class Zona
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AlmacenId { get; set; }
    public Almacen Almacen { get; set; } = null!;
    public required string Nombre { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Ubicacion> Ubicaciones { get; set; } = [];
}
