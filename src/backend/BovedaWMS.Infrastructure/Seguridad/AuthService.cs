using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Seguridad;

public class AuthService(
    UserManager<UsuarioApp> userManager,
    ISesionService sesionService,
    IGoogleTokenValidator googleValidator,
    BovedaWMSDbContext db) : IAuthService
{
    /// <summary>
    /// Bootstrap (R-13): el primer usuario del sistema se crea como
    /// Administrador, por correo o por Google. Nace SIN empresa; la registra
    /// en el onboarding antes de entrar al dashboard (ADR-0006). Después del
    /// bootstrap, el registro se cierra.
    /// </summary>
    public async Task<AuthResultado> RegistrarPrimerUsuarioAsync(
        RegistrarPrimerUsuarioRequest request, CancellationToken ct = default)
    {
        if (await HayUsuariosAsync(ct))
            throw new AuthException("REGISTRO_CERRADO", "El registro inicial ya fue realizado. Inicia sesión o pide una cuenta al Administrador.", 409);

        var user = new UsuarioApp
        {
            UserName = request.Email,
            Email = request.Email,
            NombreCompleto = request.NombreCompleto,
            EmpresaId = null,
            Activo = true,
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new AuthException(
                "USUARIO_INVALIDO",
                string.Join(" ", createResult.Errors.Select(e => e.Description)),
                400);
        }

        await userManager.AddToRoleAsync(user, Roles.Administrador);
        return await EmitirSesionNuevaAsync(user, ct);
    }

    public async Task<AuthResultado> LoginPasswordAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
            throw AuthException.CredencialesInvalidas();

        return await EmitirSesionNuevaAsync(user, ct);
    }

    public async Task<AuthResultado> LoginGoogleAsync(string idToken, CancellationToken ct = default)
    {
        var googleUser = await googleValidator.ValidarAsync(idToken, ct)
            ?? throw new AuthException("GOOGLE_INVALIDO", "El token de Google no es válido.");

        var user = await userManager.FindByEmailAsync(googleUser.Email);
        if (user is null)
        {
            // Bootstrap: con el sistema vacío, el primer Google crea al Administrador.
            if (await HayUsuariosAsync(ct))
                throw AuthException.SinCuentaVinculada();

            user = new UsuarioApp
            {
                UserName = googleUser.Email,
                Email = googleUser.Email,
                NombreCompleto = googleUser.Nombre
                    ?? googleUser.Email.Split('@')[0],
                EmpresaId = null,
                Activo = true,
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                throw new AuthException(
                    "USUARIO_INVALIDO",
                    string.Join(" ", createResult.Errors.Select(e => e.Description)),
                    400);
            }

            await userManager.AddToRoleAsync(user, Roles.Administrador);
        }

        // Vincular la cuenta de Google (mismo usuario, sin duplicar — CA-02).
        var logins = await userManager.GetLoginsAsync(user);
        if (!logins.Any(l => l.LoginProvider == "Google" && l.ProviderKey == googleUser.Subject))
        {
            var addResult = await userManager.AddLoginAsync(
                user, new UserLoginInfo("Google", googleUser.Subject, "Google"));
            if (!addResult.Succeeded)
            {
                throw new AuthException(
                    "GOOGLE_VINCULADO_A_OTRA_CUENTA",
                    "Esta cuenta de Google ya está vinculada a otro usuario.",
                    409);
            }
        }

        return await EmitirSesionNuevaAsync(user, ct);
    }

    public async Task<UsuarioDto> GetMeAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw AuthException.SesionInvalida();
        if (!user.Activo) throw AuthException.CuentaDeshabilitada();
        return await MapDtoAsync(user);
    }

    private async Task<AuthResultado> EmitirSesionNuevaAsync(UsuarioApp user, CancellationToken ct)
    {
        if (!user.Activo) throw AuthException.CuentaDeshabilitada();

        var dto = await MapDtoAsync(user);
        var sesion = await sesionService.CrearAsync(dto, ct);
        return new AuthResultado(sesion.Token, sesion.ExpiraEn, dto, sesion.SesionId);
    }

    private Task<bool> HayUsuariosAsync(CancellationToken ct) => db.Users.AnyAsync(ct);

    private async Task<UsuarioDto> MapDtoAsync(UsuarioApp user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UsuarioDto(
            user.Id,
            user.NombreCompleto,
            user.Email ?? user.UserName ?? string.Empty,
            user.EmpresaId,
            user.EmpresaId is null,
            roles.ToList(),
            user.Activo);
    }
}
