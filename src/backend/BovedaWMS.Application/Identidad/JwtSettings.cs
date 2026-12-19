namespace BovedaWMS.Application.Identidad;

/// <summary>Configuración JWT (sección «Jwt»; la clave llega por entorno Jwt__SigningKey).</summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "BovedaWMS";
    public string Audience { get; set; } = "BovedaWMS.Frontend";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 7;
}
