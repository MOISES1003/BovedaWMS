namespace BovedaWMS.Domain.Identidad;

/// <summary>Nombres de rol canónicos (docs/product/usuarios-y-roles.md).</summary>
public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Supervisor = "Supervisor";
    public const string Operario = "Operario";
    public const string Cliente = "Cliente";
    public const string Transportista = "Transportista";

    public static readonly IReadOnlyList<string> Todos =
    [
        Administrador, Supervisor, Operario, Cliente, Transportista,
    ];
}
