namespace Barbershop.Api.Models;

public class Agendamento
{
    public int Id { get; set; }
    public int? ClienteId { get; set; }
    public string ClienteNome { get; set; } = string.Empty;
    public string ClienteTelefone { get; set; } = string.Empty;
    public int ProfissionalId { get; set; }
    public Profissional Profissional { get; set; } = null!;
    public List<AgendamentoItem> Itens { get; set; } = [];
    public DateTimeOffset DataHoraInicio { get; set; }
    public DateTimeOffset DataHoraFim { get; set; }
    public string Status { get; set; } = StatusAgendamento.Confirmado;
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset? LembreteEnviadoEmUtc { get; set; }
    public DateTimeOffset? LembreteReservadoAteUtc { get; set; }
}

public static class StatusAgendamento
{
    public const string Confirmado = "confirmado";
    public const string Cancelado = "cancelado";
    public const string Remarcado = "remarcado";
    public const string Concluido = "concluido";
}
