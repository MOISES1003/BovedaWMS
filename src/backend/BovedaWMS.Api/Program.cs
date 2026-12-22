using System.Text;
using BovedaWMS.Application;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Application.Trazabilidad;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Api.Seguridad;
using BovedaWMS.Infrastructure;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Capas registradas (ADR-0004): Application no conoce infraestructura.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Identity contra EF (stores en Infrastructure, registro aquí: proyecto web).
// Política de contraseñas de la spec-001 (explícita; son los valores por
// defecto de Identity): longitud, dígito, mayúscula, minúscula y símbolo.
builder.Services.AddIdentity<UsuarioApp, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddEntityFrameworkStores<BovedaWMSDbContext>()
    .AddDefaultTokenProviders();

// JWT (ADR-0002): la clave SOLO llega por entorno (Jwt__SigningKey).
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? new JwtSettings();
if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey) || jwtSettings.SigningKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey no configurada o demasiado corta (mín. 32 caracteres). " +
        "Defínela por variable de entorno Jwt__SigningKey (ver docs/development/).");
}

builder.Services
    .AddAuthentication(options =>
    {
        // Esquema predeterminado para autenticar solicitudes.
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        // Esquema que responde cuando falta o falla la autenticación.
        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        // Esquema que responde cuando el usuario no tiene permisos.
        options.DefaultForbidScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SigningKey)
            ),

            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // El JWT viaja en la cookie HttpOnly `boveda_sesion` (ADR-0007). No se
        // acepta `Authorization: Bearer` desde el frontend: la sesión es del backend.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue(SesionCookie.Nombre, out var cookie) &&
                    !string.IsNullOrWhiteSpace(cookie))
                {
                    context.Token = cookie;
                }
                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();

// Datos garantizados al arranque: catálogo de roles y catálogo maestro de
// unidades de medida, por nombre/código y con UUID v7 generados (ADR-0006 y
// ADR-0009). No se siembran empresas ni otros registros.
builder.Services.AddHostedService<RolSeederHostedService>();
builder.Services.AddHostedService<UnidadMedidaSeederHostedService>();

// OpenAPI nativo (se expone solo en Development, más abajo) + esquema Bearer.
builder.Services.AddOpenApi(options =>
{
    // Los comentarios XML (<summary>) los lee el generador desde el archivo
    // de documentación que produce GenerateDocumentationFile (ver csproj).
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["CookieSesion"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = SesionCookie.Nombre,
            Description = "Cookie HttpOnly con el JWT de sesión (emitida por POST /api/v1/auth/login).",
        };
        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        if (context.Description.RelativePath == "health" ||
            context.Description.ActionDescriptor.EndpointMetadata.Any(m => m is IAllowAnonymous))
            return Task.CompletedTask;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("CookieSesion", context.Document)] = [],
        });
        return Task.CompletedTask;
    });
});

// Orígenes del frontend (CORS con credenciales para la cookie de sesión).
// En producción se configuran por entorno: Cors__Origenes__0, __1, …
var origenesFrontend = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? ["http://localhost:5173", "http://127.0.0.1:5173"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(origenesFrontend)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()
        .WithExposedHeaders(SesionCookie.CabeceraExpiracion));
});

var app = builder.Build();

// Errores de autenticación/negocio como ProblemDetails con code estable (api-rest.md).
async Task EscribirProblemDetails(HttpContext context, int status, string code, string mensaje)
{
    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(new ProblemDetails
    {
        Title = mensaje,
        Status = status,
        Detail = mensaje,
        Extensions = { ["code"] = code, ["traceId"] = context.TraceIdentifier },
    });
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AuthException ex)
    {
        if (context.Response.HasStarted) throw;
        // Cookie de sesión inválida/caducada: se borra para no repetir el 401.
        if (ex.Code is "SESION_INVALIDA" or "SESION_EXPIRADA" or "CUENTA_DESHABILITADA")
            SesionCookie.Borrar(context);
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
    catch (AlmacenException ex)
    {
        if (context.Response.HasStarted) throw;
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
    catch (CatalogoException ex)
    {
        if (context.Response.HasStarted) throw;
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
    catch (PedidosException ex)
    {
        if (context.Response.HasStarted) throw;
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
    catch (TrazabilidadException ex)
    {
        if (context.Response.HasStarted) throw;
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
});

// CORS antes del CSRF y de la autenticación: las respuestas (incluidos los
// rechazos por origen) llevan las cabeceras necesarias para que el navegador
// pueda leerlas, incluida la fecha de expiración de la sesión.
app.UseCors("Frontend");

// Protección CSRF (ADR-0007): la autenticación viaja en cookie, así que las
// peticiones que modifican estado deben venir de un origen permitido. Las
// herramientas sin navegador (tests) no envían Origin y no se bloquean.
app.Use(async (context, next) =>
{
    var metodo = context.Request.Method;
    if (HttpMethods.IsPost(metodo) || HttpMethods.IsPut(metodo) ||
        HttpMethods.IsPatch(metodo) || HttpMethods.IsDelete(metodo))
    {
        var origen = context.Request.Headers.Origin.ToString();
        var propio = $"{context.Request.Scheme}://{context.Request.Host}";
        if (!string.IsNullOrEmpty(origen) &&
            !origenesFrontend.Contains(origen, StringComparer.OrdinalIgnoreCase) &&
            !string.Equals(origen, propio, StringComparison.OrdinalIgnoreCase))
        {
            await EscribirProblemDetails(
                context, StatusCodes.Status403Forbidden, "CSRF_ORIGEN_INVALIDO",
                "El origen de la petición no está permitido.");
            return;
        }
    }

    await next();
});

app.Use(async (context, next) =>
{
    var logger = context.RequestServices
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("BovedaWMS.HttpDiagnostics");

    var hasSesion = context.Request.Cookies.ContainsKey(SesionCookie.Nombre);

    logger.LogInformation(
        "HTTP IN: {Method} {Path} | Cookie de sesión: {HasSesion}",
        context.Request.Method,
        context.Request.Path,
        hasSesion
    );

    await next();

    logger.LogInformation(
        "HTTP OUT: {Method} {Path} | Status: {StatusCode}",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode
    );
});

app.UseAuthentication();
// Sesión deslizante (ADR-0007): autentica con la cookie, renueva el JWT en cada
// respuesta y aplica la inactividad configurada por la empresa.
app.UseMiddleware<SesionDeslizanteMiddleware>();
app.UseAuthorization();
app.MapControllers();

// Documentación interactiva SOLO en desarrollo (nunca en producción):
// /openapi/v1.json (crudo) y /scalar/v1 (UI para probar endpoints).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Salud del servicio (sin dependencias: no toca la base de datos).
app.MapGet("/health", () => Results.Ok(new { status = "ok", servicio = "BovedaWMS.Api" }));

app.Run();

// Visible para las pruebas de integración HTTP (Microsoft.AspNetCore.Mvc.Testing).
public partial class Program { }
