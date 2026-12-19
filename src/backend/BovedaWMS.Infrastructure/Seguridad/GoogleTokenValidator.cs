using BovedaWMS.Application.Identidad;
using Google.Apis.Auth;
using Google.Apis.Util;
using Microsoft.Extensions.Configuration;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>Verifica ID tokens de Google Identity Services (firma, audiencia, emisor, correo verificado).</summary>
public class GoogleTokenValidator(IConfiguration configuration) : IGoogleTokenValidator
{
    public async Task<GoogleUserInfo?> ValidarAsync(string idToken, CancellationToken ct = default)
    {
        var clientId = configuration["Authentication:Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(idToken))
            return null;

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, SystemClock.Default, false);

            if (!string.Equals(payload.Audience as string, clientId, StringComparison.Ordinal))
                return null;
            if (payload.Issuer is not ("https://accounts.google.com" or "accounts.google.com"))
                return null;
            if (payload.EmailVerified != true || string.IsNullOrWhiteSpace(payload.Email))
                return null;

            return new GoogleUserInfo(payload.Subject, payload.Email, payload.Name);
        }
        catch (Exception ex) when (ex is InvalidJwtException or ArgumentException or TaskCanceledException)
        {
            return null;
        }
    }
}
