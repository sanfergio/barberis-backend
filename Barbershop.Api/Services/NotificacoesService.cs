using Barbershop.Api.Dtos;
using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Services;

public sealed class NotificacoesService(IAgendaRepository agendas, AgendaService agenda, AppDbContext db, NotificacoesEventos eventos) : INotificacoesService
{
    public void Registrar(NotificacaoAgendamento notificacao) => db.NotificacoesAgendamento.Add(notificacao);

    public void Publicar(int donoId) => eventos.Publicar(donoId);

    public async Task<List<NotificacaoParceiroResponse>> ListarAsync(int donoId, CancellationToken cancellationToken)
    {
        var eventos = await db.NotificacoesAgendamento.AsNoTracking()
            .Where(n => n.Agendamento.Profissional.Barbearia.BarbeiroId == donoId)
            .Include(n => n.Agendamento).ThenInclude(a => a.Profissional).ThenInclude(p => p.Barbearia)
            .Include(n => n.Agendamento).ThenInclude(a => a.Itens)
            .Include(n => n.NovoAgendamento)
            .OrderByDescending(n => n.Id)
            .ToListAsync(cancellationToken);
        return eventos.Select(n => new NotificacaoParceiroResponse(
            n.Id, n.Tipo, n.Agendamento.Profissional.Barbearia.Nome,
            n.Agendamento.ClienteNome, n.Agendamento.Profissional.Nome,
            n.Agendamento.Itens.Select(i => i.Nome).ToList(),
            TimeZoneInfo.ConvertTime(n.NovoAgendamento?.DataHoraInicio ?? n.Agendamento.DataHoraInicio, agenda.Fuso),
            n.NovoAgendamento is null ? null : TimeZoneInfo.ConvertTime(n.Agendamento.DataHoraInicio, agenda.Fuso),
            n.CriadoEmUtc, n.LidoEmUtc != null)).ToList();
    }

    public async Task<bool> MarcarLidaAsync(int id, int donoId, CancellationToken cancellationToken)
    {
        var notificacao = await db.NotificacoesAgendamento
            .SingleOrDefaultAsync(n => n.Id == id && n.Agendamento.Profissional.Barbearia.BarbeiroId == donoId, cancellationToken);
        if (notificacao is null)
            return false;
        if (notificacao.LidoEmUtc is null)
        {
            notificacao.LidoEmUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        return true;
    }

    public async Task<List<LembreteParceiroResponse>> ListarLembretesAsync(int donoId, CancellationToken cancellationToken)
    {
        var agora = DateTimeOffset.UtcNow;
        var agendamentos = await agendas.ListarConfirmadosDoDonoAsync(donoId, cancellationToken);
        return agendamentos
            .Where(a => a.DataHoraInicio > agora && a.DataHoraInicio <= agora.AddHours(24))
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => new LembreteParceiroResponse(
                a.Id, a.Profissional.Barbearia.Nome, a.ClienteNome, a.Profissional.Nome,
                a.Itens.Select(i => i.Nome).ToList(),
                TimeZoneInfo.ConvertTime(a.DataHoraInicio, agenda.Fuso),
                a.LembreteEnviadoEmUtc != null))
            .ToList();
    }
}
