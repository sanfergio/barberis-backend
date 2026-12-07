using Barbershop.Api.Data;
using Microsoft.EntityFrameworkCore;
using Barbershop.Api.Repositories;
using System.Data.Common;

namespace Barbershop.Api.Services;

public class LembreteAgendamentoWorker(
    IServiceScopeFactory scopeFactory,
    NotificacoesEventos eventos,
    ILogger<LembreteAgendamentoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IAgendaRepository>().ConcluirVencidosAsync(DateTimeOffset.UtcNow, stoppingToken);
                var lembretes = scope.ServiceProvider.GetRequiredService<LembreteAgendamentoService>();
                await lembretes.EnviarPendentesAsync(stoppingToken);
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Falha ao consultar ou atualizar lembretes de agendamento.");
            }
            catch (DbException ex)
            {
                logger.LogError(ex, "Falha ao consultar ou atualizar lembretes de agendamento.");
            }
            await eventos.AguardarPendentesAsync(stoppingToken);
        }
    }
}
