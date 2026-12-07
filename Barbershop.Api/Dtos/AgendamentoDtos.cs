using System.ComponentModel.DataAnnotations;
using Barbershop.Api.Models;

namespace Barbershop.Api.Dtos;

public record AgendamentoRequest(
    [Required, StringLength(80)] string ClienteNome,
    [Required, Phone] string ClienteTelefone,
    [Range(1, int.MaxValue)] int ProfissionalId,
    [Required, MinLength(1)] List<int> ServicoIds,
    DateTime DataHoraInicio);

public record BloqueioRequest(
    [Range(1, int.MaxValue)] int ProfissionalId,
    DateTime DataHoraInicio,
    DateTime DataHoraFim,
    [StringLength(120)] string Motivo);

public record BloqueioResponse(int Id, int ProfissionalId, DateTimeOffset DataHoraInicio, DateTimeOffset DataHoraFim, string Motivo)
{
    public static BloqueioResponse De(BloqueioHorario bloqueio, TimeZoneInfo fuso) => new(
        bloqueio.Id,
        bloqueio.ProfissionalId,
        TimeZoneInfo.ConvertTime(bloqueio.DataHoraInicio, fuso),
        TimeZoneInfo.ConvertTime(bloqueio.DataHoraFim, fuso),
        bloqueio.Motivo);
}

public record CancelarAgendamentoRequest([Required, Phone] string ClienteTelefone);

public record RemarcarAgendamentoRequest([Required, Phone] string ClienteTelefone, DateTime DataHoraInicio);

public sealed record RemarcarParceiroRequest([Required] DateTime? DataHoraInicio);

public sealed record DiaAgendaResponse(string Data, bool Agendado, bool Cancelado, bool Confirmado, bool Concluido);

public sealed record LembreteParceiroResponse(
    int Id,
    string Barbearia,
    string Cliente,
    string Profissional,
    List<string> Servicos,
    DateTimeOffset DataHoraInicio,
    bool EmailEnviado);

public record AgendamentoItemResponse(int ServicoId, string Nome, decimal Preco, int DuracaoMinutos)
{
    public static AgendamentoItemResponse De(AgendamentoItem item) =>
        new(item.ServicoId, item.Nome, item.Preco, item.DuracaoMinutos);
}

public record AgendamentoResponse(
    int Id,
    string ClienteNome,
    string ClienteTelefone,
    int ProfissionalId,
    string ProfissionalNome,
    List<AgendamentoItemResponse> Servicos,
    decimal Total,
    int DuracaoMinutos,
    DateTimeOffset DataHoraInicio,
    DateTimeOffset DataHoraFim,
    string Status)
{
    public static AgendamentoResponse De(Agendamento agendamento, TimeZoneInfo fuso) => new(
        agendamento.Id,
        agendamento.ClienteNome,
        agendamento.ClienteTelefone,
        agendamento.ProfissionalId,
        agendamento.Profissional.Nome,
        agendamento.Itens.Select(AgendamentoItemResponse.De).ToList(),
        agendamento.Itens.Sum(i => i.Preco),
        agendamento.Itens.Sum(i => i.DuracaoMinutos),
        TimeZoneInfo.ConvertTime(agendamento.DataHoraInicio, fuso),
        TimeZoneInfo.ConvertTime(agendamento.DataHoraFim, fuso),
        agendamento.Status);
}
