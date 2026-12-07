using Barbershop.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace Barbershop.Api.Services;

public class LembreteAgendamentoWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<LembreteAgendamentoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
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
        }
    }
}
