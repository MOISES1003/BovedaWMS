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
/// Pipeline HTTP real del módulo Catálogo (spec-003) sobre BD en memoria:
/// permisos por rol, unicidades (409), búsqueda rápida y baja lógica.
/// </summary>
public class CatalogoIntegracionTests
{
    private const string ClavePrueba = "clave-de-pruebas-integracion-0123456789abcdef";

    private sealed class BovedaFactory : WebApplicationFactory<Program>
    {
        private readonly string _nombreBd = $"catalogo-integracion-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:SigningKey", ClavePrueba);
            builder.UseSetting("Cors:Origenes:0", "http://localhost:5173");

            builder.ConfigureServices(services =>
            {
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
    public async Task Catalogo_AltaDuplicadoLotesYBajaLogica_PermisosPorRol()
    {
        using var factory = new BovedaFactory();
        var admin = factory.CreateClient();

        // Bootstrap del Administrador + onboarding de la empresa.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/auth/register", new
        {
            nombreCompleto = "Ana Admin",
            email = "admin@catalogo.com",
            password = "ClavePrueba1!",
        }))
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var unidades = await ObtenerUnidadesMaestrasAsync(admin);
        var kgId = unidades["KG"];
        var unId = unidades["UN"];

        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Catálogo",
            ruc = "20333333333",
            direccion = "Av. Catálogo 1",
            telefono = (string?)null,
            email = (string?)null,
            unidadesMedida = new object[]
            {
                new { unidadMedidaId = kgId, decimales = 1, cantidadMinima = 0.5m, incremento = 0.5m },
                new { unidadMedidaId = unId, decimales = 0, cantidadMinima = 1m, incremento = 1m },
            },
        }))
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        // CA-01: alta válida → 201 y activa; aparece en la búsqueda de formularios.
        Guid productoId;
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/productos", new
        {
            sku = " sku-001 ",
            nombre = "Arroz Extra",
            descripcion = "Bolsa de 5 kg",
            unidadMedidaId = kgId,
            codigoBarras = "7501234567890",
            requiereLote = true,
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var dto = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            productoId = dto.GetProperty("id").GetGuid();
            Assert.Equal("SKU-001", dto.GetProperty("sku").GetString());
            Assert.True(dto.GetProperty("activo").GetBoolean());
            Assert.Equal(kgId, dto.GetProperty("unidadMedidaId").GetGuid());
            Assert.Equal("KG", dto.GetProperty("unidadMedida").GetString());
            Assert.Equal("Kilogramo", dto.GetProperty("unidadMedidaNombre").GetString());
            Assert.Equal(1, dto.GetProperty("decimales").GetInt32());
            Assert.Equal(0.5m, dto.GetProperty("cantidadMinima").GetDecimal());
            Assert.Equal(0.5m, dto.GetProperty("incremento").GetDecimal());
        }

        using (var respuesta = await admin.GetAsync("/api/v1/productos/buscar?q=750123"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var items = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(productoId, items[0].GetProperty("id").GetGuid());
        }

        // CA-02: SKU duplicado en la empresa → 409 SKU_DUPLICADO.
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/productos", new
        {
            sku = "sku-001",
            nombre = "Otro nombre",
            descripcion = (string?)null,
            unidadMedidaId = kgId,
            codigoBarras = (string?)null,
            requiereLote = false,
        }))
        {
            Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
            Assert.Equal("SKU_DUPLICADO", await LeerCodigoAsync(respuesta));
        }

        // CA-03: lote con vencimiento asociado y visible.
        using (var respuesta = await admin.PostAsJsonAsync($"/api/v1/productos/{productoId}/lotes", new
        {
            codigo = "L-01",
            fechaElaboracion = "2026-12-01",
            fechaVencimiento = "2027-12-01",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var lote = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("L-01", lote.GetProperty("codigo").GetString());
            Assert.True(lote.GetProperty("activo").GetBoolean());
        }

        // Código de lote repetido en el mismo producto → 409.
        using (var respuesta = await admin.PostAsJsonAsync($"/api/v1/productos/{productoId}/lotes", new
        {
            codigo = "l-01",
            fechaElaboracion = (string?)null,
            fechaVencimiento = (string?)null,
        }))
        {
            Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
            Assert.Equal("LOTE_CODIGO_DUPLICADO", await LeerCodigoAsync(respuesta));
        }

        using (var respuesta = await admin.GetAsync($"/api/v1/productos/{productoId}/lotes"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var lotes = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("L-01", Assert.Single(lotes.EnumerateArray()).GetProperty("codigo").GetString());
        }

        // CA-05: un Operario lee pero no escribe (403).
        using (var respuesta = await admin.PostAsJsonAsync("/api/v1/admin/usuarios", new
        {
            nombreCompleto = "Operario de Prueba",
            email = "operario@catalogo.com",
            password = "ClavePrueba1!",
            rol = "Operario",
        }))
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var operario = factory.CreateClient();
        using (var respuesta = await operario.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "operario@catalogo.com",
            password = "ClavePrueba1!",
        }))
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        using (var respuesta = await operario.PostAsJsonAsync("/api/v1/productos", new
        {
            sku = "SKU-PROHIBIDO",
            nombre = "No debe crear",
            descripcion = (string?)null,
            unidadMedidaId = unId,
            codigoBarras = (string?)null,
            requiereLote = false,
        }))
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);

        using (var respuesta = await operario.GetAsync("/api/v1/productos"))
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        // CA-04: producto desactivado sale del listado de búsqueda, no del de administración.
        using (var respuesta = await admin.PutAsJsonAsync($"/api/v1/productos/{productoId}", new
        {
            sku = "SKU-001",
            nombre = "Arroz Extra",
            descripcion = "Bolsa de 5 kg",
            unidadMedidaId = kgId,
            codigoBarras = "7501234567890",
            requiereLote = true,
            activo = false,
        }))
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        using (var respuesta = await admin.GetAsync("/api/v1/productos/buscar?q=SKU-001"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var items = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(0, items.GetArrayLength());
        }

        using (var respuesta = await admin.GetAsync("/api/v1/productos?search=SKU-001"))
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var pagina = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
            var item = Assert.Single(pagina.GetProperty("items").EnumerateArray());
            Assert.False(item.GetProperty("activo").GetBoolean());
        }

        // Sin cookie de sesión → 401.
        var anonimo = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync("/api/v1/productos")).StatusCode);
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

    private static async Task<string?> LeerCodigoAsync(HttpResponseMessage respuesta)
    {
        var json = await respuesta.Content.ReadAsStringAsync();
        var root = JsonDocument.Parse(json).RootElement;
        return root.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
