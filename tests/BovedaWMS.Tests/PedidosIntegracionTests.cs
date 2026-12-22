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
/// Pipeline HTTP real del módulo Pedidos (spec-004) sobre BD en memoria:
/// CA-01 (alta y evento), CA-02 (líneas), CA-04 (almacén), CA-05 (edición
/// solo en Registrado), CA-06 (Operario consulta, no crea) y alta rápida de
/// cliente (CA-03 en API).
/// </summary>
public class PedidosIntegracionTests
{
    private const string ClavePrueba = "clave-de-pruebas-integracion-0123456789abcdef";

    private sealed class BovedaFactory : WebApplicationFactory<Program>
    {
        private readonly string _nombreBd = $"pedidos-integracion-{Guid.NewGuid()}";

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

        public IServiceScope CrearScope() => Services.CreateScope();
    }

    [Fact]
    public async Task Pedidos_AltaEdicionPermisosYErroresDeRegla()
    {
        using var factory = new BovedaFactory();
        var admin = factory.CreateClient();

        // Bootstrap del Administrador + onboarding de la empresa.
        using (var r = await admin.PostAsJsonAsync("/api/v1/auth/register", new
        {
            nombreCompleto = "Ana Admin",
            email = "admin@pedidos.com",
            password = "ClavePrueba1!",
        }))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var unidades = await ObtenerUnidadesMaestrasAsync(admin);
        var kgId = unidades["KG"];

        using (var r = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Pedidos",
            ruc = "20444444444",
            direccion = "Av. Empresa 1",
            telefono = (string?)null,
            email = (string?)null,
            unidadesMedida = new object[]
            {
                new { unidadMedidaId = kgId, decimales = 1, cantidadMinima = 0.5m, incremento = 0.5m },
            },
        }))
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        // Datos base: almacén y dos productos.
        Guid almacenId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/almacenes", new
        {
            codigo = "ALM-01",
            nombre = "Almacén Central",
            direccion = "Av. Central 100",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            almacenId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }

        async Task<Guid> CrearProductoAsync(string sku, string nombre)
        {
            using var r = await admin.PostAsJsonAsync("/api/v1/productos", new
            {
                sku,
                nombre,
                descripcion = (string?)null,
                unidadMedidaId = kgId,
                codigoBarras = (string?)null,
                requiereLote = false,
            });
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            return JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }

        var producto1 = await CrearProductoAsync("SKU-001", "Arroz");
        var producto2 = await CrearProductoAsync("SKU-002", "Fideo");

        // CA-03 (API): alta rápida de cliente; validación de tipo.
        using (var r = await admin.PostAsJsonAsync("/api/v1/clientes", new
        {
            tipo = "otro",
            nombre = "Inválido",
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", await LeerCodigoAsync(r));
        }

        Guid clienteId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/clientes", new
        {
            tipo = "persona",
            nombre = "María Cliente",
            email = "maria@clientes.com",
            telefono = "999888777",
            direccion = (string?)null,
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            clienteId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }
        using (var r = await admin.GetAsync("/api/v1/clientes?search=maria"))
        {
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var pagina = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(1, pagina.GetProperty("total").GetInt32());
        }

        // CA-01: alta válida (con producto repetido que se agrupa) → 201.
        Guid pedidoId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. Entrega 456",
            ventanaEntregaInicio = (string?)null,
            ventanaEntregaFin = (string?)null,
            notas = "Entregar por la tarde",
            lineas = new[]
            {
                new { productoId = producto1, cantidad = 2m },
                new { productoId = producto2, cantidad = 1m },
                new { productoId = producto1, cantidad = 3m },
            },
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            var dto = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
            pedidoId = dto.GetProperty("id").GetGuid();
            Assert.Equal("Registrado", dto.GetProperty("estado").GetString());
            Assert.StartsWith($"PED-{DateTime.UtcNow.Year}-", dto.GetProperty("numero").GetString());
            Assert.Equal(2, dto.GetProperty("lineas").GetArrayLength());
            Assert.Contains(
                dto.GetProperty("lineas").EnumerateArray(),
                l => l.GetProperty("productoId").GetGuid() == producto1 &&
                     l.GetProperty("cantidad").GetDecimal() == 5m);
            var linea = dto.GetProperty("lineas").EnumerateArray()
                .Single(l => l.GetProperty("productoId").GetGuid() == producto1);
            Assert.Equal(kgId, linea.GetProperty("unidadMedidaId").GetGuid());
            Assert.Equal("KG", linea.GetProperty("unidadMedida").GetString());
            Assert.Equal(1, linea.GetProperty("decimales").GetInt32());
            Assert.Equal(0.5m, linea.GetProperty("cantidadMinima").GetDecimal());
            Assert.Equal(0.5m, linea.GetProperty("incremento").GetDecimal());
        }

        // Evento inicial en la BD con el rol del actor.
        using (var scope = factory.CrearScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();
            var evento = await db.EventosTrazabilidad.SingleAsync(e => e.PedidoId == pedidoId);
            Assert.Null(evento.EstadoAnterior);
            Assert.Equal("Registrado", evento.EstadoNuevo);
            Assert.Equal("Administrador", evento.ActorRol);
            Assert.Equal("Registrado", (await db.Pedidos.FindAsync(pedidoId))!.Estado);
        }

        // CA-02: sin líneas → 400.
        using (var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. Entrega 456",
            lineas = Array.Empty<object>(),
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", await LeerCodigoAsync(r));
        }

        // CA-04: almacén inactivo → 400 al crear el pedido.
        Guid almacenInactivoId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/almacenes", new
        {
            codigo = "ALM-02",
            nombre = "Almacén Inactivo",
            direccion = "Av. Inactiva 200",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            almacenInactivoId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }
        using (var r = await admin.PutAsJsonAsync($"/api/v1/almacenes/{almacenInactivoId}", new
        {
            codigo = "ALM-02",
            nombre = "Almacén Inactivo",
            direccion = "Av. Inactiva 200",
            activo = false,
        }))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        using (var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId = almacenInactivoId,
            direccionEntrega = "Jr. Entrega 456",
            lineas = new[] { new { productoId = producto1, cantidad = 1m } },
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", await LeerCodigoAsync(r));
        }

        // CA-06: un Operario consulta pero no crea (403).
        using (var r = await admin.PostAsJsonAsync("/api/v1/admin/usuarios", new
        {
            nombreCompleto = "Operario Pedidos",
            email = "operario@pedidos.com",
            password = "ClavePrueba1!",
            rol = "Operario",
        }))
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        var operario = factory.CreateClient();
        using (var r = await operario.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "operario@pedidos.com",
            password = "ClavePrueba1!",
        }))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        using (var r = await operario.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. X",
            lineas = new[] { new { productoId = producto1, cantidad = 1m } },
        }))
            Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);

        using (var r = await operario.GetAsync("/api/v1/pedidos"))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        using (var r = await operario.GetAsync($"/api/v1/pedidos/{pedidoId}"))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        // Edición en Registrado → 200 con líneas reemplazadas.
        using (var r = await admin.PutAsJsonAsync($"/api/v1/pedidos/{pedidoId}", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. Corregida 789",
            notas = (string?)null,
            lineas = new[] { new { productoId = producto2, cantidad = 7m } },
        }))
        {
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var dto = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("Jr. Corregida 789", dto.GetProperty("direccionEntrega").GetString());
            var linea = Assert.Single(dto.GetProperty("lineas").EnumerateArray());
            Assert.Equal(producto2, linea.GetProperty("productoId").GetGuid());
            Assert.Equal(7m, linea.GetProperty("cantidad").GetDecimal());
        }

        // CA-05: pedido en Validado → 409 al editar.
        using (var scope = factory.CrearScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BovedaWMSDbContext>();
            var pedido = (await db.Pedidos.FindAsync(pedidoId))!;
            pedido.Estado = "Validado";
            await db.SaveChangesAsync();
        }

        using (var r = await admin.PutAsJsonAsync($"/api/v1/pedidos/{pedidoId}", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "No debe guardarse",
            lineas = new[] { new { productoId = producto1, cantidad = 1m } },
        }))
        {
            Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
            Assert.Equal("PEDIDO_NO_EDITABLE", await LeerCodigoAsync(r));
        }

        // Listado con filtro y búsqueda.
        using (var r = await admin.GetAsync("/api/v1/pedidos?estado=Validado&search=Corregida"))
        {
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var pagina = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(1, pagina.GetProperty("total").GetInt32());
        }

        // Sin cookie de sesión → 401.
        var anonimo = factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonimo.GetAsync("/api/v1/pedidos")).StatusCode);
    }

    [Fact]
    public async Task Pedidos_FechasSinHoraYR04ContraUnidad_CA07_CA08()
    {
        using var factory = new BovedaFactory();
        var admin = factory.CreateClient();

        using (var r = await admin.PostAsJsonAsync("/api/v1/auth/register", new
        {
            nombreCompleto = "Ana Admin",
            email = "admin@fechas.com",
            password = "ClavePrueba1!",
        }))
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);

        var unidades = await ObtenerUnidadesMaestrasAsync(admin);
        var kgId = unidades["KG"];

        using (var r = await admin.PostAsJsonAsync("/api/v1/empresa", new
        {
            nombre = "Empresa Fechas",
            ruc = "20555555555",
            direccion = "Av. Fechas 1",
            unidadesMedida = new object[]
            {
                new { unidadMedidaId = kgId, decimales = 1, cantidadMinima = 0.5m, incremento = 0.5m },
            },
        }))
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);

        Guid almacenId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/almacenes", new
        {
            codigo = "ALM-01",
            nombre = "Central",
            direccion = "Av. Central 100",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            almacenId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }

        Guid productoId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/productos", new
        {
            sku = "SKU-KG",
            nombre = "Arroz",
            unidadMedidaId = kgId,
            requiereLote = false,
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            productoId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }

        Guid clienteId;
        using (var r = await admin.PostAsJsonAsync("/api/v1/clientes", new
        {
            tipo = "persona",
            nombre = "Cliente Fechas",
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            clienteId = JsonDocument.Parse(await r.Content.ReadAsStringAsync())
                .RootElement.GetProperty("id").GetGuid();
        }

        // CA-07: ventana invertida → 400.
        using (var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. 1",
            ventanaEntregaInicio = "2026-12-24",
            ventanaEntregaFin = "2026-12-23",
            lineas = new[] { new { productoId, cantidad = 1m } },
        }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", await LeerCodigoAsync(r));
        }

        // CA-08: cantidad bajo mínimo, con demasiados decimales o fuera de incremento → 400.
        foreach (var cantidad in new[] { 0.25m, 1.25m, 1.3m })
        {
            using var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
            {
                clienteId,
                almacenId,
                direccionEntrega = "Jr. 1",
                lineas = new[] { new { productoId, cantidad } },
            });
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", await LeerCodigoAsync(r));
        }

        // Fechas válidas y cantidad válida → 201, fechas sin hora y datos de unidad.
        using (var r = await admin.PostAsJsonAsync("/api/v1/pedidos", new
        {
            clienteId,
            almacenId,
            direccionEntrega = "Jr. 1",
            ventanaEntregaInicio = "2026-12-24",
            ventanaEntregaFin = "2026-12-26",
            lineas = new[] { new { productoId, cantidad = 1.5m } },
        }))
        {
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            var dto = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("2026-12-24", dto.GetProperty("ventanaEntregaInicio").GetString());
            Assert.Equal("2026-12-26", dto.GetProperty("ventanaEntregaFin").GetString());
            var linea = Assert.Single(dto.GetProperty("lineas").EnumerateArray());
            Assert.Equal("KG", linea.GetProperty("unidadMedida").GetString());
            Assert.Equal(1.5m, linea.GetProperty("cantidad").GetDecimal());
        }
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
