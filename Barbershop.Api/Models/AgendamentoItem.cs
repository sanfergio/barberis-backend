namespace Barbershop.Api.Models;

public class AgendamentoItem
{
    public int Id { get; set; }
    public int AgendamentoId { get; set; }
    public Agendamento Agendamento { get; set; } = null!;
    public int ServicoId { get; set; }
    public Servico Servico { get; set; } = null!;
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
}
