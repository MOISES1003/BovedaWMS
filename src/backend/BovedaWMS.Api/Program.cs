using System.Text;
using BovedaWMS.Application;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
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

        // Eventos de diagnóstico JWT.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                Console.WriteLine(
                    "[JWT] OnMessageReceived ejecutado"
                );

                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine(
                    $"[JWT] AuthenticationFailed: {context.Exception.Message}"
                );

                return Task.CompletedTask;
            },

            OnTokenValidated = context =>
            {
                Console.WriteLine(
                    "[JWT] TokenValidated: " +
                    context.Principal?.Identity?.IsAuthenticated
                );

                var roles = context.Principal?.Claims
                    .Where(claim =>
                        claim.Type ==
                        context.Options.TokenValidationParameters.RoleClaimType)
                    .Select(claim => claim.Value);

                Console.WriteLine(
                    "[JWT] Roles: " +
                    string.Join(", ", roles ?? [])
                );

                return Task.CompletedTask;
            },

            OnChallenge = context =>
            {
                Console.WriteLine(
                    $"[JWT] Challenge: {context.Error} - {context.ErrorDescription}"
                );

                return Task.CompletedTask;
            },

            OnForbidden = context =>
            {
                Console.WriteLine(
                    "[JWT] Forbidden: el usuario no tiene permisos."
                );

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddAuthorization();

builder.Services.AddControllers();

// OpenAPI nativo (se expone solo en Development, más abajo) + esquema Bearer.
builder.Services.AddOpenApi(options =>
{
    // Los comentarios XML (<summary>) los lee el generador desde el archivo
    // de documentación que produce GenerateDocumentationFile (ver csproj).
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token JWT de sesión (respuesta de POST /api/v1/auth/login).",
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
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [],
        });
        return Task.CompletedTask;
    });
});

// CORS solo para el frontend en desarrollo (Vite). En producción se
// restringe al dominio real; las credenciales permiten la cookie de refresh.
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy => policy
        .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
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
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
    catch (AlmacenException ex)
    {
        if (context.Response.HasStarted) throw;
        await EscribirProblemDetails(context, ex.HttpStatus, ex.Code, ex.Message);
    }
});

app.Use(async (context, next) =>
{
    var logger = context.RequestServices
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("BovedaWMS.HttpDiagnostics");

    var hasAuthorization =
        context.Request.Headers.ContainsKey("Authorization");

    logger.LogInformation(
        "HTTP IN: {Method} {Path} | Authorization: {HasAuthorization}",
        context.Request.Method,
        context.Request.Path,
        hasAuthorization
    );

    await next();

    logger.LogInformation(
        "HTTP OUT: {Method} {Path} | Status: {StatusCode}",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode
    );
});

app.UseCors("FrontendDev");
app.UseAuthentication();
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
