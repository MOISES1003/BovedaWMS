namespace BovedaWMS.Application.Identidad;

public record LoginRequest(string Email, string Password);

public record GoogleLoginRequest(string IdToken);

/// <summary>Solo válido cuando el sistema no tiene ningún usuario (bootstrap del primer Administrador).</summary>
public record RegistrarPrimerUsuarioRequest(string NombreCompleto, string Email, string Password);

public record UsuarioDto(
    Guid Id,
    string NombreCompleto,
    string Email,
    Guid? EmpresaId,
    bool EmpresaPendiente,
    IReadOnlyList<string> Roles,
    bool Activo);

/// <summary>
/// Respuesta de sesión. El JWT no viaja en el cuerpo: se entrega en la cookie
/// HttpOnly `boveda_sesion` (ADR-0007). `ExpiraEn` permite al frontend
/// programar el aviso/redirección por inactividad.
/// </summary>
public record SesionDto(
    DateTime ExpiraEn,
    UsuarioDto Usuario);

public record CrearUsuarioRequest(
    string NombreCompleto,
    string Email,
    string Password,
    string Rol);

/// <summary>Configuración inicial de una unidad de medida en el onboarding (ADR-0009).</summary>
public record CrearEmpresaUnidadMedidaRequest(
    Guid UnidadMedidaId,
    int Decimales,
    decimal CantidadMinima,
    decimal Incremento);

/// <summary>
/// Alta de la empresa del Administrador tras el login (onboarding, ADR-0006).
/// Enmienda 2026-12-22: exige seleccionar al menos una unidad de medida con
/// su configuración inicial (ADR-0009); no se asume ninguna por defecto.
/// </summary>
public record CrearEmpresaRequest(
    string Nombre,
    string Ruc,
    string Direccion,
    string? Telefono,
    string? Email,
    IReadOnlyList<CrearEmpresaUnidadMedidaRequest>? UnidadesMedida);

public record RestablecerPasswordRequest(string NuevaPassword);

/// <summary>Resultado interno: el token solo se usa para escribir la cookie.</summary>
public record AuthResultado(
    string Token,
    DateTime ExpiraEn,
    UsuarioDto Usuario,
    Guid SesionId);
