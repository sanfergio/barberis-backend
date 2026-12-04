namespace Barbershop.Api.Models;

public static class Papeis
{
    public const string Barbeiro = "Barbeiro";
    public const string Cliente = "Cliente";
}

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public string SenhaHash { get; set; } = string.Empty;
    public string Papel { get; set; } = Papeis.Cliente;
}
