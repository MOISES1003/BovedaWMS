using System.Net.Mail;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Seguridad;

/// <summary>
/// Onboarding del Administrador (ADR-0006): crea su empresa y la asigna al
/// usuario que nació sin ella. Sin datos fijos: todo sale del formulario.
/// </summary>
public class OnboardingService(
    BovedaWMSDbContext db,
    UserManager<UsuarioApp> userManager) : IOnboardingService
{
    public async Task<UsuarioDto> RegistrarEmpresaAsync(
        CrearEmpresaRequest request, Guid usuarioId, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == usuarioId, ct)
            ?? throw AuthException.SesionInvalida();

        if (user.EmpresaId is not null)
            throw new AuthException("EMPRESA_YA_REGISTRADA", "La cuenta ya tiene una empresa registrada.", 409);

        var nombre = NormalizarObligatorio(request.Nombre, "la razón social", 200);
        var ruc = NormalizarRuc(request.Ruc);
        var direccion = NormalizarObligatorio(request.Direccion, "la dirección", 300);
        var telefono = NormalizarOpcional(request.Telefono, "el teléfono", 30);
        var email = NormalizarOpcional(request.Email, "el correo", 200);
        if (email is not null && !MailAddress.TryCreate(email, out _))
            throw DatosInvalidos("El correo de la empresa no tiene un formato válido.");

        if (await db.Set<Empresa>().AnyAsync(e => e.Ruc == ruc, ct))
            throw new AuthException("RUC_DUPLICADO", "Ya existe una empresa registrada con este RUC.", 409);

        // Enmienda 2026-12-22 (ADR-0009): el alta exige al menos una unidad
        // de medida del catálogo maestro con su configuración inicial.
        var unidadesRequest = request.UnidadesMedida;
        if (unidadesRequest is null || unidadesRequest.Count == 0)
            throw DatosInvalidos("Debes seleccionar al menos una unidad de medida para la empresa.");

        var idsUnidad = new HashSet<Guid>();
        foreach (var item in unidadesRequest)
        {
            if (item is null)
                throw DatosInvalidos("La selección de unidades de medida contiene un elemento inválido.");
            if (item.UnidadMedidaId == Guid.Empty)
                throw DatosInvalidos("Una unidad de medida seleccionada no indica su identificador.");
            if (!idsUnidad.Add(item.UnidadMedidaId))
                throw DatosInvalidos("Una unidad de medida está repetida en la selección.");
        }

        var ids = idsUnidad.ToList();
        var maestras = await db.Set<Domain.Catalogo.UnidadMedida>()
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(ct);
        if (maestras.Count != ids.Count)
            throw DatosInvalidos("Una unidad de medida seleccionada no existe en el catálogo maestro.");

        var maestrasPorId = maestras.ToDictionary(u => u.Id);
        foreach (var item in unidadesRequest)
        {
            var maestro = maestrasPorId[item.UnidadMedidaId];
            var error = BovedaWMS.Application.Catalogo.UnidadMedidaReglas.Validar(
                maestro, item.Decimales, item.CantidadMinima, item.Incremento);
            if (error is not null)
                throw DatosInvalidos(error);
        }

        var ahora = DateTime.UtcNow;
        var empresa = new Empresa
        {
            Nombre = nombre,
            Ruc = ruc,
            Direccion = direccion,
            Telefono = telefono,
            Email = email,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        db.Set<Empresa>().Add(empresa);
        foreach (var item in unidadesRequest)
        {
            db.Set<Domain.Catalogo.EmpresaUnidadMedida>().Add(new Domain.Catalogo.EmpresaUnidadMedida
            {
                EmpresaId = empresa.Id,
                UnidadMedidaId = item.UnidadMedidaId,
                Decimales = item.Decimales,
                CantidadMinima = item.CantidadMinima,
                Incremento = item.Incremento,
                Activo = true,
                CreadoEn = ahora,
                ActualizadoEn = ahora,
            });
        }

        user.EmpresaId = empresa.Id;
        user.Empresa = empresa;
        await db.SaveChangesAsync(ct);

        var roles = await userManager.GetRolesAsync(user);
        return new UsuarioDto(
            user.Id,
            user.NombreCompleto,
            user.Email ?? user.UserName ?? string.Empty,
            user.EmpresaId,
            EmpresaPendiente: false,
            roles.ToList(),
            user.Activo);
    }

    private static string NormalizarObligatorio(string? valor, string campo, int maximo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio))
            throw DatosInvalidos($"Falta {campo}.");
        if (limpio.Length > maximo)
            throw DatosInvalidos($"El campo {campo} supera {maximo} caracteres.");
        return limpio;
    }

    private static string? NormalizarOpcional(string? valor, string campo, int maximo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio)) return null;
        if (limpio.Length > maximo)
            throw DatosInvalidos($"El campo {campo} supera {maximo} caracteres.");
        return limpio;
    }

    private static string NormalizarRuc(string? valor)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio) || limpio.Length != 11 || !limpio.All(char.IsAsciiDigit))
            throw DatosInvalidos("El RUC debe tener exactamente 11 dígitos.");
        return limpio;
    }

    private static AuthException DatosInvalidos(string mensaje) =>
        new("EMPRESA_DATOS_INVALIDOS", mensaje, 400);
}
