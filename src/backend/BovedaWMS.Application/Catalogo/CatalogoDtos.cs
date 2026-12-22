namespace BovedaWMS.Application.Catalogo;

public record ProductoDto(
    Guid Id,
    Guid EmpresaId,
    string Sku,
    string Nombre,
    string? Descripcion,
    Guid UnidadMedidaId,
    string UnidadMedida,
    string UnidadMedidaNombre,
    int Decimales,
    decimal CantidadMinima,
    decimal Incremento,
    string? CodigoBarras,
    bool RequiereLote,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record LoteDto(
    Guid Id,
    Guid EmpresaId,
    Guid ProductoId,
    string Codigo,
    DateOnly? FechaElaboracion,
    DateOnly? FechaVencimiento,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record CrearProductoRequest(
    string Sku,
    string Nombre,
    string? Descripcion,
    Guid UnidadMedidaId,
    string? CodigoBarras,
    bool RequiereLote);

/// <summary>Edición completa; `Activo=false` desactiva (baja lógica, spec-003).</summary>
public record EditarProductoRequest(
    string Sku,
    string Nombre,
    string? Descripcion,
    Guid UnidadMedidaId,
    string? CodigoBarras,
    bool RequiereLote,
    bool Activo);

public record CrearLoteRequest(
    string Codigo,
    DateOnly? FechaElaboracion,
    DateOnly? FechaVencimiento);

/// <summary>Edición completa del lote; `Activo=false` lo desactiva (baja lógica).</summary>
public record EditarLoteRequest(
    string Codigo,
    DateOnly? FechaElaboracion,
    DateOnly? FechaVencimiento,
    bool Activo);

/// <summary>Catálogo maestro global de unidades de medida (ADR-0009).</summary>
public record UnidadMedidaMaestraDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string Descripcion,
    bool AdmiteDecimales,
    int DecimalesSugeridos,
    decimal CantidadMinimaSugerida,
    decimal IncrementoSugerido);

/// <summary>Unidad maestra con la configuración vigente de la empresa del token.</summary>
public record UnidadMedidaEmpresaDto(
    Guid UnidadMedidaId,
    string Codigo,
    string Nombre,
    string Descripcion,
    bool AdmiteDecimales,
    int Decimales,
    decimal CantidadMinima,
    decimal Incremento,
    bool Activo,
    int DecimalesSugeridos,
    decimal CantidadMinimaSugerida,
    decimal IncrementoSugerido,
    DateTime? ActualizadoEn);

/// <summary>Upsert de la configuración de la empresa para una unidad maestra.</summary>
public record ConfigurarUnidadMedidaRequest(
    int Decimales,
    decimal CantidadMinima,
    decimal Incremento,
    bool? Activo);
