namespace BovedaWMS.Application.Almacen;

public record EmpresaDto(
    Guid Id,
    string Nombre,
    string Ruc,
    string Direccion,
    string? Telefono,
    string? Email,
    bool Activo,
    int MinutosInactividadSesion);

/// <summary>Configuración de sesión de la empresa (solo Administrador, ADR-0007).</summary>
public record ConfigurarSesionRequest(int MinutosInactividadSesion);

public record AlmacenDto(
    Guid Id,
    Guid EmpresaId,
    string Codigo,
    string Nombre,
    string Direccion,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

/// <summary>Zona / área física: el nombre visible sale de la zona de taxonomía.</summary>
public record ZonaDto(
    Guid Id,
    Guid AlmacenId,
    Guid TaxonomiaZonaId,
    string Nombre,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

/// <summary>Punto de almacenaje físico: el código y nombre visibles salen de la taxonomía.</summary>
public record UbicacionDto(
    Guid Id,
    Guid ZonaId,
    Guid TaxonomiaPuntoId,
    string Codigo,
    string? Nombre,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

/// <summary>Árbol empresa → almacenes → zonas/áreas → puntos de almacenaje (pantalla Almacenes y selector de topbar).</summary>
public record EstructuraDto(EmpresaDto Empresa, IReadOnlyList<AlmacenArbolDto> Almacenes);

public record AlmacenArbolDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string Direccion,
    bool Activo,
    IReadOnlyList<ZonaArbolDto> Zonas);

public record ZonaArbolDto(
    Guid Id,
    Guid TaxonomiaZonaId,
    string Nombre,
    bool Activo,
    IReadOnlyList<UbicacionDto> Ubicaciones);

public record CrearAlmacenRequest(string Codigo, string Nombre, string Direccion);

/// <summary>Edición completa; `Activo=false` desactiva (baja lógica, spec-002).</summary>
public record EditarAlmacenRequest(string Codigo, string Nombre, string Direccion, bool Activo);

/// <summary>Enmienda 2026-12-22: la zona física selecciona una zona de taxonomía.</summary>
public record CrearZonaRequest(Guid TaxonomiaZonaId);

public record EditarZonaRequest(Guid TaxonomiaZonaId, bool Activo);

public record CrearUbicacionRequest(Guid TaxonomiaPuntoId);

public record EditarUbicacionRequest(Guid TaxonomiaPuntoId, bool Activo);

public record TaxonomiaPuntoDto(
    Guid Id,
    string Codigo,
    string? Nombre,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record TaxonomiaZonaDto(
    Guid Id,
    string Nombre,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn,
    IReadOnlyList<TaxonomiaPuntoDto> Puntos);

public record TaxonomiaDto(
    IReadOnlyList<TaxonomiaZonaDto> Zonas,
    IReadOnlyList<TaxonomiaPuntoDto> Puntos);

public record CrearTaxonomiaZonaRequest(string Nombre);

public record EditarTaxonomiaZonaRequest(string Nombre, bool Activo);

public record CrearTaxonomiaPuntoRequest(string Codigo, string? Nombre);

public record EditarTaxonomiaPuntoRequest(string Codigo, string? Nombre, bool Activo);

public record AsignarTaxonomiaPuntoRequest(Guid PuntoId);
