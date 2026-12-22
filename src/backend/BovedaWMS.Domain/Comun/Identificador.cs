namespace BovedaWMS.Domain.Comun;

/// <summary>
/// Único punto de generación de identificadores del dominio. Usa UUID v7
/// (ordenable en el tiempo), nunca GUIDs fijos escritos a mano (ADR-0006).
/// </summary>
public static class Identificador
{
    public static Guid Nuevo() => Guid.CreateVersion7();
}
