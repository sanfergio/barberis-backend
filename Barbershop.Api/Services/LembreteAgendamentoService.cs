using System.Globalization;
using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Services;

public class LembreteAgendamentoService(
    AppDbContext db,
    IEmailService email,
    TimeZoneInfo fuso,
    ILogger<LembreteAgendamentoService> logger)
{
    public async Task<int> EnviarPendentesAsync(CancellationToken cancellationToken = default)
    {
        var agora = DateTimeOffset.UtcNow;
        var limite = agora.AddHours(24);
        var candidatos = await db.Agendamentos
            .Where(a => a.Status == StatusAgendamento.Confirmado && a.ClienteId != null && a.LembreteEnviadoEmUtc == null)
            .Select(a => new { a.Id, a.DataHoraInicio })
            .ToListAsync(cancellationToken);
        var ids = candidatos
            .Where(a => a.DataHoraInicio > agora && a.DataHoraInicio <= limite)
            .Select(a => a.Id)
            .ToList();
        var enviados = 0;

        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var reservadoAte = agora.AddMinutes(10);
            var reservado = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE \"Agendamentos\" SET \"LembreteReservadoAteUtc\" = {reservadoAte} WHERE \"Id\" = {id} AND \"Status\" = {StatusAgendamento.Confirmado} AND \"LembreteEnviadoEmUtc\" IS NULL AND (\"LembreteReservadoAteUtc\" IS NULL OR \"LembreteReservadoAteUtc\" < {agora})",
                cancellationToken);
            if (reservado == 0)
            {
                continue;
            }

            try
            {
                var agendamento = await db.Agendamentos
                    .Include(a => a.Profissional)
                    .ThenInclude(p => p.Barbearia)
                    .Include(a => a.Itens)
                    .SingleAsync(a => a.Id == id, cancellationToken);
                var cliente = await db.Clientes.SingleAsync(c => c.Id == agendamento.ClienteId, cancellationToken);
                var dataHoraLocal = TimeZoneInfo.ConvertTime(agendamento.DataHoraInicio, fuso);

                await email.EnviarLembreteAsync(new LembreteEmail(
                    cliente.Email,
                    agendamento.ClienteNome,
                    agendamento.Profissional.Barbearia.Nome,
                    agendamento.Profissional.Nome,
                    dataHoraLocal.ToString("dd/MM/yyyy 'às' HH:mm", CultureInfo.GetCultureInfo("pt-BR")),
                    string.Join(", ", agendamento.Itens.Select(i => i.Nome)),
                    "Seu próximo agendamento",
                    "Seu horário está chegando. Confira os detalhes:",
                    ""));

                agendamento.LembreteEnviadoEmUtc = agora;
                agendamento.LembreteReservadoAteUtc = null;
                await db.SaveChangesAsync(cancellationToken);
                enviados++;
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException or DbUpdateException)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }

                logger.LogError(ex, "Falha ao enviar lembrete do agendamento {AgendamentoId}.", id);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE \"Agendamentos\" SET \"LembreteReservadoAteUtc\" = NULL WHERE \"Id\" = {id} AND \"LembreteEnviadoEmUtc\" IS NULL",
                    cancellationToken);
                db.ChangeTracker.Clear();
            }
        }

        return enviados + await EnviarAlteracoesAsync(cancellationToken);
    }

    private async Task<int> EnviarAlteracoesAsync(CancellationToken cancellationToken)
    {
        var ids = await db.NotificacoesAgendamento
            .Where(n => n.EnviadoParceiroEmUtc == null || (n.Agendamento.ClienteId != null && n.EnviadoEmUtc == null))
            .OrderBy(n => n.Id).Select(n => n.Id).ToListAsync(cancellationToken);
        var enviados = 0;
        foreach (var id in ids)
        {
            var agora = DateTimeOffset.UtcNow;
            var reservadoAte = agora.AddMinutes(10);
            var reservado = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE \"NotificacoesAgendamento\" SET \"ReservadoAteUtc\" = {reservadoAte} WHERE \"Id\" = {id} AND (\"ReservadoAteUtc\" IS NULL OR \"ReservadoAteUtc\" < {agora})",
                cancellationToken);
            if (reservado == 0)
                continue;

            try
            {
                var notificacao = await db.NotificacoesAgendamento
                    .Include(n => n.Agendamento).ThenInclude(a => a.Profissional).ThenInclude(p => p.Barbearia)
                    .Include(n => n.Agendamento).ThenInclude(a => a.Itens)
                    .Include(n => n.NovoAgendamento)
                    .SingleAsync(n => n.Id == id, cancellationToken);
                var antigo = notificacao.Agendamento;
                var remarcado = notificacao.Tipo == StatusAgendamento.Remarcado;
                if (remarcado && notificacao.NovoAgendamento is null)
                    throw new InvalidOperationException("Agendamento remarcado sem novo horário.");
                if (!remarcado && notificacao.Tipo != StatusAgendamento.Cancelado && notificacao.Tipo != StatusAgendamento.Confirmado)
                    throw new InvalidOperationException("Tipo de notificação desconhecido.");

                string Formatar(DateTimeOffset data) =>
                    TimeZoneInfo.ConvertTime(data, fuso).ToString("dd/MM/yyyy 'às' HH:mm", CultureInfo.GetCultureInfo("pt-BR"));
                var titulo = notificacao.Tipo switch
                {
                    StatusAgendamento.Confirmado => "Agendamento confirmado",
                    StatusAgendamento.Cancelado => "Agendamento cancelado",
                    _ => "Agendamento remarcado"
                };
                var mensagemCliente = notificacao.Tipo switch
                {
                    StatusAgendamento.Confirmado => "Seu agendamento foi confirmado. Confira os detalhes:",
                    StatusAgendamento.Cancelado => "Seu agendamento foi cancelado. Confira os detalhes:",
                    _ => "Seu agendamento foi remarcado. Confira o novo horário:"
                };
                LembreteEmail CriarEmail(string endereco, string nome, string mensagem) => new(
                    endereco, nome, antigo.Profissional.Barbearia.Nome,
                    antigo.Profissional.Nome,
                    Formatar(remarcado ? notificacao.NovoAgendamento!.DataHoraInicio : antigo.DataHoraInicio),
                    string.Join(", ", antigo.Itens.Select(i => i.Nome)),
                    titulo, mensagem, remarcado ? Formatar(antigo.DataHoraInicio) : "", antigo.ClienteNome);

                if (antigo.ClienteId != null && notificacao.EnviadoEmUtc == null)
                {
                    var cliente = await db.Clientes.SingleAsync(c => c.Id == antigo.ClienteId, cancellationToken);
                    if (await TentarEnviarAsync(CriarEmail(cliente.Email, antigo.ClienteNome, mensagemCliente), id, cancellationToken))
                    {
                        notificacao.EnviadoEmUtc = DateTimeOffset.UtcNow;
                        await db.SaveChangesAsync(cancellationToken);
                        enviados++;
                    }
                }
                if (notificacao.EnviadoParceiroEmUtc == null)
                {
                    var parceiro = await db.Barbeiros.SingleAsync(b => b.Id == antigo.Profissional.Barbearia.BarbeiroId, cancellationToken);
                    if (await TentarEnviarAsync(CriarEmail(parceiro.Email, parceiro.Nome, "Houve uma atualização na agenda. Confira os detalhes:"), id, cancellationToken))
                    {
                        notificacao.EnviadoParceiroEmUtc = DateTimeOffset.UtcNow;
                        await db.SaveChangesAsync(cancellationToken);
                        enviados++;
                    }
                }
                notificacao.ReservadoAteUtc = null;
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException or DbUpdateException)
            {
                if (cancellationToken.IsCancellationRequested)
                    throw;
                logger.LogError(ex, "Falha ao enviar notificação de alteração {NotificacaoId}.", id);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE \"NotificacoesAgendamento\" SET \"ReservadoAteUtc\" = NULL WHERE \"Id\" = {id}",
                    cancellationToken);
                db.ChangeTracker.Clear();
            }
        }
        return enviados;
    }

    private async Task<bool> TentarEnviarAsync(LembreteEmail mensagem, int id, CancellationToken cancellationToken)
    {
        try
        {
            await email.EnviarLembreteAsync(mensagem);
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
        {
            if (cancellationToken.IsCancellationRequested)
                throw;
            logger.LogError(ex, "Falha ao enviar e-mail da notificação {NotificacaoId}.", id);
            return false;
        }
    }
}
