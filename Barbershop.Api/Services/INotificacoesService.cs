using Barbershop.Api.Dtos;
using Barbershop.Api.Models;

namespace Barbershop.Api.Services;

public interface INotificacoesService
{
    Task<List<LembreteParceiroResponse>> ListarLembretesAsync(int donoId, CancellationToken cancellationToken);
    Task<List<NotificacaoParceiroResponse>> ListarAsync(int donoId, CancellationToken cancellationToken);
    Task<bool> MarcarLidaAsync(int id, int donoId, CancellationToken cancellationToken);
    void Registrar(NotificacaoAgendamento notificacao);
    void Publicar(int donoId);
}
