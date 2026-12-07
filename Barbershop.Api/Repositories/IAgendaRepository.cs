using Barbershop.Api.Models;

namespace Barbershop.Api.Repositories;

public interface IAgendaRepository
{
    Task<List<Agendamento>> ListarDoClienteAsync(int clienteId, string telefone);
    Task<Agendamento?> BuscarConfirmadoDoClienteAsync(int id, int clienteId, string telefone);
    Task<Agendamento?> BuscarConfirmadoDoDonoAsync(int id, int donoId);
    Task<Agendamento?> BuscarDoClienteAsync(int id, int clienteId, string telefone);
    Task<Agendamento?> BuscarDoDonoAsync(int id, int donoId);
    Task<int> ConcluirVencidosAsync(DateTimeOffset agora, CancellationToken cancellationToken = default);
    Task<List<Agendamento>> ListarConfirmadosDoProfissionalAsync(int profissionalId);
    Task<List<Agendamento>> ListarDoProfissionalAsync(int profissionalId);
    Task<List<Agendamento>> ListarConfirmadosDoDonoAsync(int donoId, CancellationToken cancellationToken);
    Task<List<BloqueioHorario>> ListarBloqueiosDoProfissionalAsync(int profissionalId);
    Task<BloqueioHorario?> BuscarBloqueioAsync(int id);
    Task AdicionarAgendamentoAsync(Agendamento agendamento);
    Task AdicionarBloqueioAsync(BloqueioHorario bloqueio);
    Task RemoverBloqueioAsync(BloqueioHorario bloqueio);
    Task SalvarAsync();
    Task<T> ExecutarSerializavelAsync<T>(Func<Task<T>> operacao);
}
