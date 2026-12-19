namespace BovedaWMS.Application.Almacen;

public record EmpresaDto(Guid Id, string Nombre, bool Activo);

public record AlmacenDto(
    Guid Id,
    Guid EmpresaId,
    string Codigo,
    string Nombre,
    string? Direccion,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record ZonaDto(
    Guid Id,
    Guid AlmacenId,
    string Nombre,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record UbicacionDto(
    Guid Id,
    Guid ZonaId,
    string Codigo,
    bool Activo,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

/// <summary>Árbol empresa → almacenes → zonas → ubicaciones (pantalla Almacenes y selector de topbar).</summary>
public record EstructuraDto(EmpresaDto Empresa, IReadOnlyList<AlmacenArbolDto> Almacenes);

public record AlmacenArbolDto(
    Guid Id,
    string Codigo,
    string Nombre,
    string? Direccion,
    bool Activo,
    IReadOnlyList<ZonaArbolDto> Zonas);

public record ZonaArbolDto(
    Guid Id,
    string Nombre,
    bool Activo,
    IReadOnlyList<UbicacionDto> Ubicaciones);

public record CrearAlmacenRequest(string Codigo, string Nombre, string? Direccion);

/// <summary>Edición completa; `Activo=false` desactiva (baja lógica, spec-002).</summary>
public record EditarAlmacenRequest(string Codigo, string Nombre, string? Direccion, bool Activo);

public record CrearZonaRequest(string Nombre);

public record EditarZonaRequest(string Nombre, bool Activo);

public record CrearUbicacionRequest(string Codigo);

public record EditarUbicacionRequest(string Codigo, bool Activo);
