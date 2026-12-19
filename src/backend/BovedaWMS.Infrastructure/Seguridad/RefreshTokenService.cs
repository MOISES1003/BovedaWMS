using System.Security.Cryptography;
using System.Text;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>
/// Refresh tokens opacos: viaja un valor aleatorio en cookie HttpOnly,
/// en BD solo su SHA-256. Cada uso rota el token (spec-001 CA-04).
/// </summary>
public class RefreshTokenService(
    BovedaWMSDbContext db,
    IOptions<JwtSettings> options) : IRefreshTokenService
{
    public static string GenerarRaw()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    public static string Hash(string raw)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public async Task<(SesionRefresco Sesion, string Raw)> CrearAsync(
        Guid usuarioId, Guid empresaId, CancellationToken ct = default)
    {
        var raw = GenerarRaw();
        var sesion = new SesionRefresco
        {
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            TokenHash = Hash(raw),
            ExpiraEn = DateTime.UtcNow.AddDays(options.Value.RefreshTokenDays),
        };
        db.SesionesRefresco.Add(sesion);
        await db.SaveChangesAsync(ct);
        return (sesion, raw);
    }

    public async Task<RotacionRefresco> RotarAsync(string raw, CancellationToken ct = default)
    {
        var hash = Hash(raw);
        var actual = await db.SesionesRefresco
            .FirstOrDefaultAsync(s => s.TokenHash == hash, ct)
            ?? throw AuthException.SesionInvalida();

        if (actual.RevocadoEn is not null)
        {
            // Reutilizar un token ya rotado puede ser robo: revocar la cadena del usuario.
            if (actual.ReemplazadoPorId is not null)
                await RevocarTodosInternoAsync(actual.UsuarioId, ct);
            throw AuthException.SesionInvalida();
        }

        if (actual.ExpiraEn <= DateTime.UtcNow)
        {
            actual.RevocadoEn = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            throw AuthException.SesionInvalida();
        }

        var rawNuevo = GenerarRaw();
        var nueva = new SesionRefresco
        {
            UsuarioId = actual.UsuarioId,
            EmpresaId = actual.EmpresaId,
            TokenHash = Hash(rawNuevo),
            ExpiraEn = DateTime.UtcNow.AddDays(options.Value.RefreshTokenDays),
        };

        actual.RevocadoEn = DateTime.UtcNow;
        actual.ReemplazadoPorId = nueva.Id;
        db.SesionesRefresco.Add(nueva);
        await db.SaveChangesAsync(ct);

        return new RotacionRefresco(nueva, rawNuevo);
    }

    public async Task RevocarPorRawAsync(string? raw, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        var sesion = await db.SesionesRefresco
            .FirstOrDefaultAsync(s => s.TokenHash == Hash(raw) && s.RevocadoEn == null, ct);
        if (sesion is null) return;
        sesion.RevocadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public Task RevocarTodosAsync(Guid usuarioId, CancellationToken ct = default) =>
        RevocarTodosInternoAsync(usuarioId, ct);

    private async Task RevocarTodosInternoAsync(Guid usuarioId, CancellationToken ct)
    {
        var activas = await db.SesionesRefresco
            .Where(s => s.UsuarioId == usuarioId && s.RevocadoEn == null)
            .ToListAsync(ct);
        foreach (var s in activas)
            s.RevocadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
