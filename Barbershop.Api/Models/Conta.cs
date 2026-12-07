namespace Barbershop.Api.Models;

public static class Papeis
{
    public const string Barbeiro = "Barbeiro";
    public const string Cliente = "Cliente";
}

public interface IConta
{
    int Id { get; }
    string Nome { get; }
    string Email { get; }
    string? Telefone { get; }
}

public class Barbeiro : IConta
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefone { get; set; }
}

public class Cliente : IConta
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public DateTimeOffset? TermosAceitosEmUtc { get; set; }
    public string? VersaoTermosAceitos { get; set; }
}
