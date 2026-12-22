using System.Security.Cryptography;
using System.Text;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>
/// Sesión deslizante en cookie HttpOnly (ADR-0007). No hay refresh token:
/// cada respuesta autenticada emite un JWT nuevo de 1 h mientras la sesión
/// esté activa; si pasa el tiempo de inactividad configurado, la sesión se
/// revoca y la siguiente petición recibe 401 `SESION_EXPIRADA`.
/// </summary>
public class SesionService(
    BovedaWMSDbContext db,
    IJwtTokenService jwtTokenService,
    UserManager<UsuarioApp> userManager,
    IOptions<JwtSettings> jwtOptions,
    ILogger<SesionService> logger) : ISesionService
{
    public async Task<SesionEmitida> CrearAsync(UsuarioDto usuario, CancellationToken ct = default)
    {
        var ahora = DateTime.UtcNow;
        var minutos = await ResolverMinutosAsync(usuario.EmpresaId, ct);

        var sesion = new SesionUsuario
        {
            UsuarioId = usuario.Id,
            CreadoEn = ahora,
            UltimaActividadEn = ahora,
            ExpiraEn = ahora,
        };

        var (token, expiraJwt, jti) = jwtTokenService.CrearAccessToken(usuario, sesion.Id);
        var expiraSesion = Minimo(expiraJwt, ahora.AddMinutes(MinutosEfectivos(minutos)));
        sesion.ExpiraEn = expiraSesion;
        sesion.Tokens.Add(new SesionToken
        {
            SesionId = sesion.Id,
            TokenHash = Hash(jti),
            EmitidoEn = ahora,
            ExpiraEn = expiraJwt,
        });

        db.SesionesUsuario.Add(sesion);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Sesión creada {SesionId} para usuario {UsuarioId} (inactividad {Minutos} min, expira {ExpiraEn:O}).",
            sesion.Id, usuario.Id, minutos, expiraSesion);

        return new SesionEmitida(token, expiraSesion, sesion.Id);
    }

    public async Task<SesionEmitida> RenovarAsync(
        Guid sesionId, string jti, Guid usuarioId, Guid? empresaId, CancellationToken ct = default)
    {
        var sesion = await db.SesionesUsuario
            .FirstOrDefaultAsync(s => s.Id == sesionId, ct)
            ?? throw AuthException.SesionInvalida();

        if (sesion.UsuarioId != usuarioId || sesion.RevocadoEn is not null)
            throw AuthException.SesionInvalida();

        var ahora = DateTime.UtcNow;
        var usuario = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw AuthException.SesionInvalida();

        if (!usuario.Activo)
        {
            await RevocarTodasInternoAsync(usuarioId, "DESHABILITADO", ahora, ct);
            throw AuthException.CuentaDeshabilitada();
        }

        var minutos = await ResolverMinutosAsync(usuario.EmpresaId ?? empresaId, ct);
        var limite = ahora.AddMinutes(-minutos);

        // Inactividad: se revoca la sesión y se corta. No hay refresh que la reanime.
        if (sesion.UltimaActividadEn < limite)
        {
            sesion.RevocadoEn = ahora;
            sesion.RevocadoMotivo = "INACTIVIDAD";
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Sesión {SesionId} expirada por inactividad.", sesionId);
            throw AuthException.SesionExpirada();
        }

        // Cualquier token emitido dentro de la ventana de inactividad es
        // aceptable: cubre peticiones concurrentes y respuestas que el navegador
        // aplicó en orden distinto. Los más antiguos ya no sirven.
        var hash = Hash(jti);
        var token = await db.SesionesToken
            .FirstOrDefaultAsync(t => t.SesionId == sesionId && t.TokenHash == hash, ct);
        if (token is null || token.EmitidoEn < limite)
            throw AuthException.SesionInvalida();

        var dto = await CrearDtoAsync(usuario);
        var (nuevoToken, expiraJwt, nuevoJti) = jwtTokenService.CrearAccessToken(dto, sesion.Id);
        var expiraSesion = Minimo(expiraJwt, ahora.AddMinutes(MinutosEfectivos(minutos)));

        db.SesionesToken.Add(new SesionToken
        {
            SesionId = sesion.Id,
            TokenHash = Hash(nuevoJti),
            EmitidoEn = ahora,
            ExpiraEn = expiraJwt,
        });
        sesion.UltimaActividadEn = ahora;
        sesion.ExpiraEn = expiraSesion;

        // Limpieza de tokens que ya quedaron fuera de la ventana de inactividad.
        var caducados = await db.SesionesToken
            .Where(t => t.SesionId == sesionId && t.EmitidoEn < limite)
            .ToListAsync(ct);
        if (caducados.Count > 0)
            db.SesionesToken.RemoveRange(caducados);

        await db.SaveChangesAsync(ct);
        return new SesionEmitida(nuevoToken, expiraSesion, sesion.Id);
    }

    public async Task<SesionEmitida> ReemitirAsync(
        Guid sesionId, Guid usuarioId, CancellationToken ct = default)
    {
        var sesion = await db.SesionesUsuario
            .FirstOrDefaultAsync(s => s.Id == sesionId, ct)
            ?? throw AuthException.SesionInvalida();
        if (sesion.UsuarioId != usuarioId || sesion.RevocadoEn is not null)
            throw AuthException.SesionInvalida();

        var usuario = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw AuthException.SesionInvalida();
        if (!usuario.Activo)
        {
            await RevocarTodasInternoAsync(usuarioId, "DESHABILITADO", DateTime.UtcNow, ct);
            throw AuthException.CuentaDeshabilitada();
        }

        var ahora = DateTime.UtcNow;
        var minutos = await ResolverMinutosAsync(usuario.EmpresaId, ct);
        var dto = await CrearDtoAsync(usuario);
        var (token, expiraJwt, jti) = jwtTokenService.CrearAccessToken(dto, sesion.Id);
        var expiraSesion = Minimo(expiraJwt, ahora.AddMinutes(MinutosEfectivos(minutos)));

        db.SesionesToken.Add(new SesionToken
        {
            SesionId = sesion.Id,
            TokenHash = Hash(jti),
            EmitidoEn = ahora,
            ExpiraEn = expiraJwt,
        });
        sesion.UltimaActividadEn = ahora;
        sesion.ExpiraEn = expiraSesion;
        await db.SaveChangesAsync(ct);

        return new SesionEmitida(token, expiraSesion, sesion.Id);
    }

    private async Task<UsuarioDto> CrearDtoAsync(UsuarioApp usuario)
    {
        var roles = await userManager.GetRolesAsync(usuario);
        return new UsuarioDto(
            usuario.Id,
            usuario.NombreCompleto,
            usuario.Email ?? usuario.UserName ?? string.Empty,
            usuario.EmpresaId,
            usuario.EmpresaId is null,
            roles.ToList(),
            usuario.Activo);
    }

    public async Task RevocarAsync(Guid sesionId, CancellationToken ct = default)
    {
        var sesion = await db.SesionesUsuario
            .FirstOrDefaultAsync(s => s.Id == sesionId, ct);
        if (sesion is null || sesion.RevocadoEn is not null) return;

        sesion.RevocadoEn = DateTime.UtcNow;
        sesion.RevocadoMotivo = "LOGOUT";
        await db.SaveChangesAsync(ct);
    }

    public Task RevocarTodasAsync(Guid usuarioId, CancellationToken ct = default) =>
        RevocarTodasInternoAsync(usuarioId, "ADMIN", DateTime.UtcNow, ct);

    private async Task RevocarTodasInternoAsync(
        Guid usuarioId, string motivo, DateTime ahora, CancellationToken ct)
    {
        var activas = await db.SesionesUsuario
            .Where(s => s.UsuarioId == usuarioId && s.RevocadoEn == null)
            .ToListAsync(ct);
        if (activas.Count == 0) return;

        foreach (var sesion in activas)
        {
            sesion.RevocadoEn = ahora;
            sesion.RevocadoMotivo = motivo;
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task<int> ResolverMinutosAsync(Guid? empresaId, CancellationToken ct)
    {
        if (empresaId is null) return SesionReglas.MinutosInactividadPorDefecto;

        var minutos = await db.Set<Empresa>()
            .AsNoTracking()
            .Where(e => e.Id == empresaId)
            .Select(e => (int?)e.MinutosInactividadSesion)
            .FirstOrDefaultAsync(ct);

        return minutos is null
            ? SesionReglas.MinutosInactividadPorDefecto
            : Math.Clamp(minutos.Value, SesionReglas.MinutosInactividadMinimo, SesionReglas.MinutosInactividadMaximo);
    }

    private int MinutosEfectivos(int minutosEmpresa)
    {
        var minutosJwt = jwtOptions.Value.AccessTokenMinutes > 0
            ? jwtOptions.Value.AccessTokenMinutes
            : SesionReglas.MinutosInactividadPorDefecto;
        // El JWT no puede vivir más que su propia configuración; la sesión
        // caduca antes si la empresa configuró menos inactividad.
        return Math.Min(minutosEmpresa, minutosJwt);
    }

    private static DateTime Minimo(DateTime a, DateTime b) => a <= b ? a : b;

    private static string Hash(string jti) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(jti))).ToLowerInvariant();
}
