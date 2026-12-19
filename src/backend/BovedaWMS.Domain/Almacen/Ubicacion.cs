namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Ubicación física dentro de una zona (spec-002). Todo el stock reside en
/// una ubicación; al crear un almacén se siembra la ubicación `GENERAL`.
/// </summary>
public class Ubicacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ZonaId { get; set; }
    public Zona Zona { get; set; } = null!;
    public required string Codigo { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
