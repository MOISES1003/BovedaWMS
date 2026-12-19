namespace BovedaWMS.Domain.Identidad;

/// <summary>
/// Refresh token: en BD solo se guarda el hash (SHA-256) del valor que viaja
/// en la cookie. Al rotar, la sesión anterior queda revocada y apunta a la nueva.
/// </summary>
public class SesionRefresco
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    public UsuarioApp Usuario { get; set; } = null!;
    public Guid EmpresaId { get; set; }
    public required string TokenHash { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ExpiraEn { get; set; }
    public DateTime? RevocadoEn { get; set; }
    public Guid? ReemplazadoPorId { get; set; }
    public SesionRefresco? ReemplazadoPor { get; set; }
}
