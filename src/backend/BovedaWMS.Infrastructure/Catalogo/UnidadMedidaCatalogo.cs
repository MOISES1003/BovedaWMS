using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Catalogo;

/// <summary>
/// Catálogo maestro global de unidades de medida (ADR-0009). Se garantiza al
/// arrancar la API por código, con UUID v7 generados y sin HasData.
/// </summary>
public static class UnidadMedidaCatalogo
{
    public sealed record Definicion(
        string Codigo,
        string Nombre,
        string Descripcion,
        bool AdmiteDecimales,
        int DecimalesSugeridos,
        decimal CantidadMinimaSugerida,
        decimal IncrementoSugerido);

    /// <summary>Definiciones base del maestro global, ordenadas para lectura estable.</summary>
    public static readonly IReadOnlyList<Definicion> Definiciones =
    [
        new("UN", "Unidad",
            "Piezas individuales indivisibles. Usar en productos que se cuentan por unidades enteras.",
            false, 0, 1m, 1m),
        new("CAJA", "Caja",
            "Cajas o bultos cerrados del proveedor. Cantidad entera; ajusta el incremento si trabajas por cajas.",
            false, 0, 1m, 1m),
        new("PAQUETE", "Paquete",
            "Paquetes o fardos agrupados. Cantidad entera; indica cuántas unidades contiene el paquete en la descripción del producto.",
            false, 0, 1m, 1m),
        new("KG", "Kilogramo",
            "Peso en kilogramos con hasta tres decimales. Ideal para granel; ajusta mínimo e incremento según tu báscula.",
            true, 3, 0.001m, 0.001m),
        new("G", "Gramo",
            "Peso en gramos, admite decimales para fracciones pequeñas. Útil en productos de precisión.",
            true, 2, 1m, 1m),
        new("L", "Litro",
            "Volumen en litros con hasta tres decimales. Apropiado para líquidos; ajusta mínimo e incremento según el envase.",
            true, 3, 0.001m, 0.001m),
        new("ML", "Mililitro",
            "Volumen en mililitros, admite decimales. Útil para dosis o envases pequeños.",
            true, 2, 1m, 1m),
        new("M", "Metro",
            "Longitud en metros con hasta tres decimales. Para rollos, cables o perfiles que se cortan a medida.",
            true, 3, 0.01m, 0.01m),
    ];

    public static async Task AsegurarAsync(BovedaWMSDbContext db, CancellationToken ct = default)
    {
        var existentes = await db.Set<UnidadMedida>()
            .Select(u => u.Codigo)
            .ToListAsync(ct);

        var faltantes = Definiciones
            .Where(d => !existentes.Contains(d.Codigo, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (faltantes.Count == 0) return;

        var ahora = DateTime.UtcNow;
        foreach (var d in faltantes)
        {
            db.Set<UnidadMedida>().Add(new UnidadMedida
            {
                Codigo = d.Codigo,
                Nombre = d.Nombre,
                Descripcion = d.Descripcion,
                AdmiteDecimales = d.AdmiteDecimales,
                DecimalesSugeridos = d.DecimalesSugeridos,
                CantidadMinimaSugerida = d.CantidadMinimaSugerida,
                IncrementoSugerido = d.IncrementoSugerido,
                CreadoEn = ahora,
                ActualizadoEn = ahora,
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
