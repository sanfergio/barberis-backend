using Barbershop.Api.Dtos;
using Barbershop.Api.Models;

namespace Barbershop.Api.Services;

public interface INotificacoesService
{
    Task<List<LembreteParceiroResponse>> ListarLembretesAsync(int donoId, CancellationToken cancellationToken);
    Task<List<NotificacaoParceiroResponse>> ListarAsync(int donoId, CancellationToken cancellationToken);
    Task<List<NotificacaoParceiroResponse>> ListarDoClienteAsync(int clienteId, CancellationToken cancellationToken);
    Task<bool> MarcarLidaAsync(int id, int donoId, CancellationToken cancellationToken);
    Task<bool> MarcarLidaDoClienteAsync(int id, int clienteId, CancellationToken cancellationToken);
    void Registrar(NotificacaoAgendamento notificacao);
    Task PreservarHorariosAsync(int agendamentoId);
    void Publicar(int donoId, int? clienteId);
}
