namespace Barbershop.Api.Models;

public class BloqueioHorario
{
    public int Id { get; set; }
    public int ProfissionalId { get; set; }
    public Profissional Profissional { get; set; } = null!;
    public DateTimeOffset DataHoraInicio { get; set; }
    public DateTimeOffset DataHoraFim { get; set; }
    public string Motivo { get; set; } = string.Empty;
}
