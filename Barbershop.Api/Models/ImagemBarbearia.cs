namespace Barbershop.Api.Models;

public class ImagemBarbearia
{
    public int Id { get; set; }
    public int BarbeariaId { get; set; }
    public string Url { get; set; } = string.Empty;
    public int Ordem { get; set; }
}
