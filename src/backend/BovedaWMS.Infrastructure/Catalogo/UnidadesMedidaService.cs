using BovedaWMS.Application.Catalogo;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Catalogo;

/// <summary>
/// Unidades de medida maestras (global) y configuración por empresa
/// (ADR-0009). La configuración de una empresa se acota a su `empresaId`
/// (R-12); el maestro global es de lectura para cualquier Administrador.
/// </summary>
public class UnidadesMedidaService(BovedaWMSDbContext db) : IUnidadesMedidaService
{
    public async Task<IReadOnlyList<UnidadMedidaMaestraDto>> ListarMaestrasAsync(
        CancellationToken ct = default)
    {
        var maestras = await db.Set<UnidadMedida>()
            .AsNoTracking()
            .OrderBy(u => u.Nombre)
            .ToListAsync(ct);
        return maestras.Select(MapMaestra).ToList();
    }

    public async Task<IReadOnlyList<UnidadMedidaEmpresaDto>> ListarEmpresaAsync(
        Guid empresaId, CancellationToken ct = default)
    {
        var configuraciones = await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Where(e => e.EmpresaId == empresaId)
            .Include(e => e.UnidadMedida)
            .ToListAsync(ct);

        return configuraciones
            .OrderBy(e => e.UnidadMedida.Nombre)
            .Select(MapEmpresa)
            .ToList();
    }

    public async Task<UnidadMedidaEmpresaDto> ConfigurarAsync(
        Guid unidadMedidaId, ConfigurarUnidadMedidaRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var unidad = await db.Set<UnidadMedida>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == unidadMedidaId, ct)
            ?? throw CatalogoException.NoEncontrado("Unidad de medida no encontrada.");

        var error = UnidadMedidaReglas.Validar(
            unidad, request.Decimales, request.CantidadMinima, request.Incremento);
        if (error is not null)
            throw CatalogoException.UnidadDatosInvalidos(error);

        var existente = await db.Set<EmpresaUnidadMedida>()
            .FirstOrDefaultAsync(
                e => e.EmpresaId == empresaId && e.UnidadMedidaId == unidadMedidaId, ct);

        var activoDeseado = request.Activo ?? existente?.Activo ?? true;

        if (existente is { Activo: true } && !activoDeseado)
        {
            var enUso = await db.Set<Producto>().AnyAsync(p =>
                p.EmpresaId == empresaId &&
                p.UnidadMedidaId == unidadMedidaId &&
                p.Activo, ct);
            if (enUso)
                throw CatalogoException.UnidadEnUso(unidad.Codigo);
        }

        var ahora = DateTime.UtcNow;
        if (existente is null)
        {
            existente = new EmpresaUnidadMedida
            {
                EmpresaId = empresaId,
                UnidadMedidaId = unidadMedidaId,
                Decimales = request.Decimales,
                CantidadMinima = request.CantidadMinima,
                Incremento = request.Incremento,
                Activo = activoDeseado,
                CreadoEn = ahora,
                ActualizadoEn = ahora,
            };
            db.Set<EmpresaUnidadMedida>().Add(existente);
        }
        else
        {
            existente.Decimales = request.Decimales;
            existente.CantidadMinima = request.CantidadMinima;
            existente.Incremento = request.Incremento;
            existente.Activo = activoDeseado;
            existente.ActualizadoEn = ahora;
        }

        await db.SaveChangesAsync(ct);
        return MapEmpresa(existente, unidad);
    }

    private static UnidadMedidaMaestraDto MapMaestra(UnidadMedida u) => new(
        u.Id, u.Codigo, u.Nombre, u.Descripcion, u.AdmiteDecimales,
        u.DecimalesSugeridos, u.CantidadMinimaSugerida, u.IncrementoSugerido);

    private static UnidadMedidaEmpresaDto MapEmpresa(EmpresaUnidadMedida e) =>
        MapEmpresa(e, e.UnidadMedida);

    private static UnidadMedidaEmpresaDto MapEmpresa(
        EmpresaUnidadMedida e, UnidadMedida unidad) => new(
        e.UnidadMedidaId, unidad.Codigo, unidad.Nombre,
        unidad.Descripcion, unidad.AdmiteDecimales,
        e.Decimales, e.CantidadMinima, e.Incremento, e.Activo,
        unidad.DecimalesSugeridos, unidad.CantidadMinimaSugerida,
        unidad.IncrementoSugerido, e.ActualizadoEn);
}
