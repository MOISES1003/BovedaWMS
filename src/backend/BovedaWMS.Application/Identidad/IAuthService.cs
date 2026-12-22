namespace BovedaWMS.Application.Identidad;

public interface IAuthService
{
    Task<AuthResultado> RegistrarPrimerUsuarioAsync(RegistrarPrimerUsuarioRequest request, CancellationToken ct = default);
    Task<AuthResultado> LoginPasswordAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResultado> LoginGoogleAsync(string idToken, CancellationToken ct = default);
    Task<UsuarioDto> GetMeAsync(Guid usuarioId, CancellationToken ct = default);
}

/// <summary>
/// Onboarding del Administrador (ADR-0006): registra la empresa de un usuario
/// que nació sin ella. No siembra empresas ni datos fijos.
/// </summary>
public interface IOnboardingService
{
    Task<UsuarioDto> RegistrarEmpresaAsync(
        CrearEmpresaRequest request, Guid usuarioId, CancellationToken ct = default);
}

public interface IJwtTokenService
{
    /// <summary>Crea un JWT para la sesión indicada; devuelve también su `jti`.</summary>
    (string Token, DateTime ExpiresAt, string Jti) CrearAccessToken(UsuarioDto usuario, Guid sesionId);
}

public record GoogleUserInfo(string Subject, string Email, string? Nombre);

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo?> ValidarAsync(string idToken, CancellationToken ct = default);
}
