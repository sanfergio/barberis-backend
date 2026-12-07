namespace Barbershop.Api.Models;

public class NotificacaoAgendamento
{
    public int Id { get; set; }
    public int AgendamentoId { get; set; }
    public Agendamento Agendamento { get; set; } = null!;
    public int? NovoAgendamentoId { get; set; }
    public Agendamento? NovoAgendamento { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTimeOffset CriadoEmUtc { get; set; }
    public DateTimeOffset? DataHoraEventoUtc { get; set; }
    public DateTimeOffset? DataHoraAnteriorUtc { get; set; }
    public DateTimeOffset? EnviadoEmUtc { get; set; }
    public DateTimeOffset? EnviadoParceiroEmUtc { get; set; }
    public DateTimeOffset? ReservadoAteUtc { get; set; }
    public DateTimeOffset? LidoEmUtc { get; set; }
    public DateTimeOffset? LidoClienteEmUtc { get; set; }
}
