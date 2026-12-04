using Barbershop.Api.Models;

namespace Barbershop.Api.Repositories;

public interface IServicoRepository
{
    Task<List<Servico>> ListarAtivosDaBarbeariaAsync(int barbeariaId);
    Task<List<Servico>> ListarAtivosPorIdsAsync(int barbeariaId, List<int> ids);
    Task<Servico?> BuscarAtivoDaBarbeariaAsync(int id, int barbeariaId);
    Task<Servico?> BuscarDaBarbeariaAsync(int id, int barbeariaId);
    Task AdicionarAsync(Servico servico);
    Task SalvarAsync();
}
