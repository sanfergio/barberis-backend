namespace Barbershop.Api.Models;

public class CodigoAutenticacao
{
    public int Id { get; set; }
    public string Papel { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public DateTime ExpiraEmUtc { get; set; }
    public int TentativasFalhas { get; set; }
}
