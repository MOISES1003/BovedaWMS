using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BovedaWMS.Tests;

/// <summary>
/// Pipeline HTTP real con cookie de sesión HttpOnly y sesión deslizante
/// (ADR-0007) sobre BD en memoria. Cubre bootstrap sin empresa, 403
/// EMPRESA_PENDIENTE, onboarding, rotación del JWT por respuesta, inactividad,
/// configuración por el Administrador, logout/logout-all y CSRF por Origin.
/// </summary>
public class AutenticacionIntegracionTests
{
    private const string ClavePrueba = "clave-de-pruebas-integracion-0123456789abcdef";
    private const string RucPrueba = "20123456789";
    private const string OrigenFrontend = "http://localhost:5173";

    private sealed class BovedaFactory : WebApplicationFactory<Program>
    {
        private readonly string _nombreBd = $"integracion-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:SigningKey", ClavePrueba);
            builder.UseSetting("Cors:Origenes:0", OrigenFrontend);

            builder.ConfigureServices(services =>
            {
                // Sustituir Postgres (Neon) por InMemory para la prueba. Hay que
                // quitar también la configuración de opciones del proveedor
                // anterior; si queda, EF registra Npgsql e InMemory a la vez.
                var aQuitar = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<BovedaWMSDbContext>) ||
                                d.ServiceType == typeof(BovedaWMSDbContext) ||
                                (d.ServiceType.IsGenericType &&
                                 d.ServiceType.GetGenericTypeDefinition().Name
                                     .StartsWith("IDbContextOptionsConfiguration", StringComparison.Ordinal)))
                    .ToList();
                foreach (var descriptor in aQuitar)
                    services.Remove(descriptor);

                services.AddDbContext<BovedaWMSDbContext>(options =>
                    options.UseInMemoryDatabase(_nombreBd));
            });
        }
    }

    [Fact]
    public async Task Bootstrap_SinEmpresa_Onboarding_HabilitaEstructura_Y_RolInsuficiente403()
    {
        using var factory = new BovedaFactory();
        var adminClient = factory.CreateClient();

        // --- Bootstrap: el primer usuario nace Administrador SIN empresa ---
        var admin = await RegistrarPrimerAdministradorAsync(adminClient);
        Assert.True(admin.EmpresaPendiente);
        Assert.Null(admin.EmpresaId);
        Assert.True(admin.ExpiraEn > DateTime.UtcNow);

        // --- R-12: sin empresa no se devuelve estructura (403 EMPRESA_PENDIENTE) ---
        using (var respuesta = await adminClient.GetAsync("/api/v1/estructura"))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
            Assert.Equal("EMPRESA_PENDIENTE", await LeerCodigoAsync(respuesta));
        }

        // --- Onboarding: registra la empresa del Administrador ---
        var unidades = await ObtenerUnidadesMaestrasAsync(adminClient);
        using (var respuesta = await adminClient.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa de Prueba",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            telefono = "999888777",
            email = "contacto@empresa.com",
            unidadesMedida = UnidadesOnboarding(unidades, "KG"),
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        }

        // --- GET /auth/me: el JWT rotado ya incluye la empresa (sin re-login) ---
        var renovado = await MeAsync(adminClient);
        Assert.False(renovado.EmpresaPendiente);
        Assert.NotNull(renovado.EmpresaId);

        using (var respuesta = await adminClient.GetAsync("/api/v1/estructura"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var estructura = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            Assert.Equal(
                "Empresa de Prueba",
                estructura.RootElement.GetProperty("empresa").GetProperty("nombre").GetString());
        }

        // --- Un segundo onboarding de la misma cuenta es 409 ---
        using (var respuesta = await adminClient.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Otra Empresa",
            ruc = "20999999999",
            direccion = "Otra dirección",
            telefono = (string?)null,
            email = (string?)null,
        }))
        {
            Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
            Assert.Equal("EMPRESA_YA_REGISTRADA", await LeerCodigoAsync(respuesta));
        }

        // --- CA-01/CA-07: el Administrador crea un almacén; el Operario no ---
        using (var respuesta = await adminClient.PostAsJsonAsync("/api/v1/almacenes", new
        {
            codigo = "ALM-01",
            nombre = "Central",
            direccion = "Av. Central 123",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        }

        using (var respuesta = await adminClient.PostAsJsonAsync("/api/v1/admin/usuarios", new
        {
            nombreCompleto = "Operario de Prueba",
            email = "operario@prueba.com",
            password = "ClavePrueba1!",
            rol = "Operario",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        }

        var operarioClient = factory.CreateClient();
        await LoginAsync(operarioClient, "operario@prueba.com");
        using (var respuesta = await operarioClient.PostAsJsonAsync("/api/v1/almacenes", new
        {
            codigo = "ALM-X",
            nombre = "No debe crear",
            direccion = "Av. Central 123",
        }))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        }

        // --- Sin cookie de sesión: 401 ---
        var anonimo = factory.CreateClient();
        using var respuestaSinSesion = await anonimo.GetAsync("/api/v1/estructura");
        Assert.Equal(HttpStatusCode.Unauthorized, respuestaSinSesion.StatusCode);
    }

    [Fact]
    public async Task SesionDeslizante_RotaLaCookieEnCadaRespuesta()
    {
        using var factory = new BovedaFactory();
        var client = factory.CreateClient();

        var registro = await RegistrarPrimerAdministradorAsync(client);
        Assert.NotNull(registro.SetCookie);

        var primera = await MeAsync(client);
        var segunda = await MeAsync(client);

        Assert.NotNull(primera.SetCookie);
        Assert.NotNull(segunda.SetCookie);
        Assert.NotEqual(primera.SetCookie, segunda.SetCookie);
        Assert.True(primera.ExpiraEn > DateTime.UtcNow);
        Assert.True(segunda.ExpiraEn > DateTime.UtcNow);
    }

    [Fact]
    public async Task Inactividad_ExpiraLaSesionYDevuelve401()
    {
        using var factory = new BovedaFactory();
        var client = factory.CreateClient();
        await RegistrarPrimerAdministradorAsync(client);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();
            var sesion = await db.SesionesUsuario.OrderByDescending(s => s.CreadoEn).FirstAsync();
            sesion.UltimaActividadEn = DateTime.UtcNow.AddMinutes(-61);
            await db.SaveChangesAsync();
        }

        using var respuesta = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("SESION_EXPIRADA", await LeerCodigoAsync(respuesta));
    }

    [Fact]
    public async Task ConfiguracionSesion_SoloAdministradorYConRangoValido()
    {
        using var factory = new BovedaFactory();
        var adminClient = factory.CreateClient();
        await RegistrarPrimerAdministradorAsync(adminClient);
        await RegistrarEmpresaAsync(adminClient);

        using (var respuesta = await adminClient.PutAsJsonAsync(
            "/api/v1/empresa/actual/sesion", new { minutosInactividadSesion = 15 }))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var empresa = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            Assert.Equal(15, empresa.RootElement.GetProperty("minutosInactividadSesion").GetInt32());
        }

        using (var respuesta = await adminClient.GetAsync("/api/v1/empresa/actual"))
        {
            var empresa = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            Assert.Equal(15, empresa.RootElement.GetProperty("minutosInactividadSesion").GetInt32());
        }

        using (var respuesta = await adminClient.PutAsJsonAsync(
            "/api/v1/empresa/actual/sesion", new { minutosInactividadSesion = 2 }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Equal("SESION_MINUTOS_INVALIDOS", await LeerCodigoAsync(respuesta));
        }

        // Una sesión nueva respeta los 15 min configurados (el JWT dura 60).
        var otroAdmin = factory.CreateClient();
        var antes = DateTime.UtcNow;
        var sesion = await LoginAsync(otroAdmin, "admin@prueba.com");
        Assert.InRange(sesion.ExpiraEn, antes.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));

        await adminClient.PostAsJsonAsync("/api/v1/admin/usuarios", new
        {
            nombreCompleto = "Operario de Prueba",
            email = "operario@prueba.com",
            password = "ClavePrueba1!",
            rol = "Operario",
        });
        var operarioClient = factory.CreateClient();
        await LoginAsync(operarioClient, "operario@prueba.com");
        using (var respuesta = await operarioClient.PutAsJsonAsync(
            "/api/v1/empresa/actual/sesion", new { minutosInactividadSesion = 30 }))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        }
    }

    [Fact]
    public async Task Logout_CierraSoloLaSesionActual_LogoutAll_CierraLasDelUsuario()
    {
        using var factory = new BovedaFactory();
        var adminA = factory.CreateClient();
        await RegistrarPrimerAdministradorAsync(adminA);
        await RegistrarEmpresaAsync(adminA);
        await adminA.PostAsJsonAsync("/api/v1/admin/usuarios", new
        {
            nombreCompleto = "Operario de Prueba",
            email = "operario@prueba.com",
            password = "ClavePrueba1!",
            rol = "Operario",
        });

        // Dos sesiones del mismo Administrador en navegadores distintos.
        var adminB = factory.CreateClient();
        await LoginAsync(adminB, "admin@prueba.com");

        // Cerrar sesión en A no afecta a B.
        using (var respuesta = await adminA.PostAsync("/api/v1/auth/logout", content: null))
            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminA.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminB.GetAsync("/api/v1/auth/me")).StatusCode);

        // Logout-all desde B cierra todas las sesiones del Administrador.
        var adminC = factory.CreateClient();
        await LoginAsync(adminC, "admin@prueba.com");
        using (var respuesta = await adminB.PostAsync("/api/v1/auth/logout-all", content: null))
            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminC.GetAsync("/api/v1/auth/me")).StatusCode);

        // Otra cuenta (Operario) no se ve afectada por el logout-all del Administrador.
        var operario = factory.CreateClient();
        await LoginAsync(operario, "operario@prueba.com");
        Assert.Equal(HttpStatusCode.OK, (await operario.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Csrf_OrigenNoPermitido_Devuelve403SinTocarLaSesion()
    {
        using var factory = new BovedaFactory();
        var client = factory.CreateClient();
        await RegistrarPrimerAdministradorAsync(client);

        using (var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout"))
        {
            peticion.Headers.Add("Origin", "https://malicioso.example");
            using var respuesta = await client.SendAsync(peticion);
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
            Assert.Equal("CSRF_ORIGEN_INVALIDO", await LeerCodigoAsync(respuesta));
        }

        // La sesión sigue viva tras el intento rechazado.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);

        using (var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout"))
        {
            peticion.Headers.Add("Origin", OrigenFrontend);
            using var respuesta = await client.SendAsync(peticion);
            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        }
    }

    private sealed record Sesion(
        DateTime ExpiraEn, Guid? EmpresaId, bool EmpresaPendiente, string? SetCookie = null);

    private static async Task<Sesion> RegistrarPrimerAdministradorAsync(HttpClient client)
    {
        using var respuesta = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            nombreCompleto = "Ana Admin",
            email = "admin@prueba.com",
            password = "ClavePrueba1!",
        });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await LeerSesionAsync(respuesta);
    }

    private static async Task RegistrarEmpresaAsync(HttpClient client)
    {
        var unidades = await ObtenerUnidadesMaestrasAsync(client);
        using var respuesta = await client.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa de Prueba",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            telefono = "999888777",
            email = "contacto@empresa.com",
            unidadesMedida = UnidadesOnboarding(unidades, "KG"),
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
    }

    private static async Task<Dictionary<string, Guid>> ObtenerUnidadesMaestrasAsync(HttpClient client)
    {
        using var respuesta = await client.GetAsync("/api/v1/unidades-medida/maestras");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var items = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        return items.EnumerateArray().ToDictionary(
            u => u.GetProperty("codigo").GetString()!,
            u => u.GetProperty("id").GetGuid());
    }

    private static object[] UnidadesOnboarding(
        IReadOnlyDictionary<string, Guid> unidades, params string[] codigos) =>
        codigos.Select(codigo => (object)new
        {
            unidadMedidaId = unidades[codigo],
            decimales = codigo == "KG" ? 3 : 0,
            cantidadMinima = codigo == "KG" ? 0.001m : 1m,
            incremento = codigo == "KG" ? 0.001m : 1m,
        }).ToArray();

    [Fact]
    public async Task Onboarding_ExigeUnidadesValidasYLasGuardaComoConfiguracionInicial()
    {
        using var factory = new BovedaFactory();
        var admin = factory.CreateClient();
        await RegistrarPrimerAdministradorAsync(admin);

        // CA-10: sin unidades seleccionadas → 400 EMPRESA_DATOS_INVALIDOS.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Sin Unidades",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            unidadesMedida = Array.Empty<object>(),
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Equal("EMPRESA_DATOS_INVALIDOS", await LeerCodigoAsync(respuesta));
        }

        var unidades = await ObtenerUnidadesMaestrasAsync(admin);

        // Unidad inexistente → 400.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Sin Unidades",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            unidadesMedida = new[]
            {
                new { unidadMedidaId = Guid.NewGuid(), decimales = 0, cantidadMinima = 1m, incremento = 1m },
            },
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Equal("EMPRESA_DATOS_INVALIDOS", await LeerCodigoAsync(respuesta));
        }

        // Regla de unidad entera con decimales → 400.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Sin Unidades",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            unidadesMedida = new[]
            {
                new { unidadMedidaId = unidades["UN"], decimales = 1, cantidadMinima = 1m, incremento = 1m },
            },
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Equal("EMPRESA_DATOS_INVALIDOS", await LeerCodigoAsync(respuesta));
        }

        // Configuración válida con dos unidades → 201 y quedan guardadas.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa de Prueba",
            ruc = RucPrueba,
            direccion = "Av. Prueba 123",
            telefono = "999888777",
            email = "contacto@empresa.com",
            unidadesMedida = new object[]
            {
                new { unidadMedidaId = unidades["KG"], decimales = 2, cantidadMinima = 0.25m, incremento = 0.25m },
                new { unidadMedidaId = unidades["UN"], decimales = 0, cantidadMinima = 1m, incremento = 1m },
            },
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        }

        using (var respuesta = await admin.GetAsync("/api/v1/unidades-medida"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var lista = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(2, lista.GetArrayLength());
            var kg = lista.EnumerateArray().Single(u => u.GetProperty("codigo").GetString() == "KG");
            Assert.Equal(2, kg.GetProperty("decimales").GetInt32());
            Assert.Equal(0.25m, kg.GetProperty("cantidadMinima").GetDecimal());
            Assert.True(kg.GetProperty("activo").GetBoolean());
        }
    }

    [Fact]
    public async Task Arranque_SiembraRolesYUnidadesMaestrasConUuidV7()
    {
        using var factory = new BovedaFactory();
        // Crear un cliente arranca el servidor y ejecuta los hosted services.
        factory.CreateClient();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();

        // CA-11: 5 roles y catálogo maestro de unidades con UUID v7 generados.
        Assert.Equal(5, await db.Roles.CountAsync());
        var unidades = await db.UnidadesMedida.ToListAsync();
        Assert.NotEmpty(unidades);
        Assert.Contains(unidades, u => u.Codigo == "KG");
        Assert.All(unidades, u => Assert.Equal('7', u.Id.ToString()[14]));
        Assert.Empty(db.EmpresasUnidadesMedida);
        Assert.Empty(db.Set<BovedaWMS.Domain.Almacen.Empresa>());
    }

    private static async Task<Sesion> LoginAsync(HttpClient client, string email)
    {
        using var respuesta = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email, password = "ClavePrueba1!" });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await LeerSesionAsync(respuesta);
    }

    private static async Task<Sesion> MeAsync(HttpClient client)
    {
        using var respuesta = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(respuesta.Headers.TryGetValues("X-Sesion-Expira-En", out var expira));
        Assert.False(string.IsNullOrWhiteSpace(expira.FirstOrDefault()));
        return await LeerSesionAsync(respuesta);
    }

    private static async Task<Sesion> LeerSesionAsync(HttpResponseMessage respuesta)
    {
        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        Assert.False(json.TryGetProperty("accessToken", out _));
        var expiraEn = json.GetProperty("expiraEn").GetDateTime().ToUniversalTime();

        var usuario = json.GetProperty("usuario");
        var empresaPendiente = usuario.GetProperty("empresaPendiente").GetBoolean();
        var empresaId = usuario.GetProperty("empresaId");

        var setCookie = respuesta.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(c => c.StartsWith("boveda_sesion=", StringComparison.Ordinal))
            : null;

        return new Sesion(
            expiraEn,
            empresaId.ValueKind == JsonValueKind.Null ? null : empresaId.GetGuid(),
            empresaPendiente,
            setCookie);
    }

    private static async Task<string?> LeerCodigoAsync(HttpResponseMessage respuesta)
    {
        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return json.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
