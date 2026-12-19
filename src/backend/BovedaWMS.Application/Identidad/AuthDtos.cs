namespace BovedaWMS.Application.Identidad;

public record LoginRequest(string Email, string Password);

public record GoogleLoginRequest(string IdToken);

/// <summary>Solo válido cuando el sistema no tiene ningún usuario (bootstrap del primer Administrador).</summary>
public record RegistrarPrimerUsuarioRequest(string NombreCompleto, string Email, string Password);

public record UsuarioDto(
    Guid Id,
    string NombreCompleto,
    string Email,
    Guid EmpresaId,
    IReadOnlyList<string> Roles,
    bool Activo);

public record AuthResponseDto(
    string AccessToken,
    DateTime ExpiresAt,
    UsuarioDto Usuario);

public record CrearUsuarioRequest(
    string NombreCompleto,
    string Email,
    string Password,
    string Rol,
    Guid? EmpresaId);

public record RestablecerPasswordRequest(string NuevaPassword);

/// <summary>Resultado interno: además del DTO público lleva el refresh en crudo (solo para la cookie).</summary>
public record AuthResultado(
    string AccessToken,
    DateTime ExpiresAt,
    UsuarioDto Usuario,
    string RefreshTokenRaw,
    DateTime RefreshExpiresAt);
