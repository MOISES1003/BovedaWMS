using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PersistenciaAlmacen = BovedaWMS.Infrastructure.Persistencia.Almacen;

namespace BovedaWMS.Tests;

/// <summary>
/// Pipeline HTTP real (JwtBearer + [Authorize]) sobre la app completa con BD
/// en memoria: el token recién emitido por login debe autorizar, y sin token
/// o sin rol debe responder 401/403. Cubre el fallo «401 pese a logearme»:
/// si la validación del JWT cambiara (firma/issuer/rol), este test lo caza.
/// </summary>
public class AutenticacionIntegracionTests
{
    private const string ClavePrueba = "clave-de-pruebas-integracion-0123456789abcdef";

    private sealed class BovedaFactory : WebApplicationFactory<Program>
    {
        private readonly string _nombreBd = $"integracion-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:SigningKey", ClavePrueba);

            builder.ConfigureServices(services =>
            {
                // Sustituir Postgres (Neon) por InMemory para la prueba.
                var aQuitar = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<BovedaWMSDbContext>) ||
                                d.ServiceType == typeof(BovedaWMSDbContext))
                    .ToList();
                foreach (var descriptor in aQuitar)
                    services.Remove(descriptor);

                services.AddDbContext<BovedaWMSDbContext>(options =>
                    options.UseInMemoryDatabase(_nombreBd));
            });
        }
    }

    [Fact]
    public async Task Login_TokenRecienEmitido_AutorizaEstructura_RolInsuficiente403_SinToken401()
    {
        using var factory = new BovedaFactory();
        var client = factory.CreateClient();

        // --- Datos: un Administrador y un Operario en la Empresa Principal ---
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();
            db.Database.EnsureCreated();

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioApp>>();
            await CrearUsuarioAsync(userManager, "admin@prueba.com", Roles.Administrador);
            await CrearUsuarioAsync(userManager, "operario@prueba.com", Roles.Operario);
        }

        // --- CA-01: login emite token y ese token autoriza GET /estructura ---
        var tokenAdmin = await LoginAsync(client, "admin@prueba.com");

        using var peticionEstructura = new HttpRequestMessage(HttpMethod.Get, "/api/v1/estructura");
        peticionEstructura.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenAdmin);
        using var respuestaEstructura = await client.SendAsync(peticionEstructura);

        Assert.Equal(HttpStatusCode.OK, respuestaEstructura.StatusCode);
        var estructuraJson = JsonDocument.Parse(
            await respuestaEstructura.Content.ReadAsStringAsync());
        Assert.Equal(
            "Empresa Principal",
            estructuraJson.RootElement.GetProperty("empresa").GetProperty("nombre").GetString());

        // --- Sin token: 401 ---
        using var respuestaSinToken = await client.GetAsync("/api/v1/estructura");
        Assert.Equal(HttpStatusCode.Unauthorized, respuestaSinToken.StatusCode);

        // --- CA-07: rol insuficiente para escribir: 403 (autenticado, sin permiso) ---
        var tokenOperario = await LoginAsync(client, "operario@prueba.com");
        using var peticionPost = new HttpRequestMessage(HttpMethod.Post, "/api/v1/almacenes")
        {
            Content = JsonContent.Create(new { codigo = "ALM-X", nombre = "No debe crear", direccion = (string?)null }),
        };
        peticionPost.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenOperario);
        using var respuestaPost = await client.SendAsync(peticionPost);

        Assert.Equal(HttpStatusCode.Forbidden, respuestaPost.StatusCode);
    }

    private static async Task CrearUsuarioAsync(
        UserManager<UsuarioApp> userManager, string email, string rol)
    {
        var usuario = new UsuarioApp
        {
            UserName = email,
            Email = email,
            NombreCompleto = $"Usuario {rol}",
            EmpresaId = PersistenciaAlmacen.EmpresaConfiguration.EmpresaPrincipalId,
            Activo = true,
        };
        var resultado = await userManager.CreateAsync(usuario, "ClavePrueba1!");
        Assert.True(resultado.Succeeded,
            string.Join(" ", resultado.Errors.Select(e => e.Description)));
        await userManager.AddToRoleAsync(usuario, rol);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email)
    {
        using var respuesta = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email, password = "ClavePrueba1!" });
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }
}
