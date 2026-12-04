namespace Barbershop.Api.Models;

public class Servico
{
    public int Id { get; set; }
    public int BarbeariaId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
    public bool Ativo { get; set; } = true;
    public bool EhPacote { get; set; }
    public List<PacoteItem> ItensDoPacote { get; set; } = [];
}
