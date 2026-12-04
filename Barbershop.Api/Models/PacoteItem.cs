namespace Barbershop.Api.Models;

public class PacoteItem
{
    public int Id { get; set; }
    public int PacoteId { get; set; }
    public Servico Pacote { get; set; } = null!;
    public int ServicoId { get; set; }
    public Servico Servico { get; set; } = null!;
}
