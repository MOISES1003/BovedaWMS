namespace BovedaWMS.Application.Identidad;

public interface IAuthService
{
    Task<AuthResultado> RegistrarPrimerUsuarioAsync(RegistrarPrimerUsuarioRequest request, CancellationToken ct = default);
    Task<AuthResultado> LoginPasswordAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResultado> LoginGoogleAsync(string idToken, CancellationToken ct = default);
    Task<AuthResultado> RefreshAsync(string refreshTokenRaw, CancellationToken ct = default);
    Task RevokeAsync(string? refreshTokenRaw, CancellationToken ct = default);
    Task<UsuarioDto> GetMeAsync(Guid usuarioId, CancellationToken ct = default);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) CrearAccessToken(UsuarioDto usuario);
}

public record GoogleUserInfo(string Subject, string Email, string? Nombre);

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo?> ValidarAsync(string idToken, CancellationToken ct = default);
}
