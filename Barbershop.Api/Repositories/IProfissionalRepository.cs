using Barbershop.Api.Models;

namespace Barbershop.Api.Repositories;

public interface IProfissionalRepository
{
    Task<List<Profissional>> ListarAtivosAsync();
    Task<List<Profissional>> ListarAtivosDaBarbeariaAsync(int barbeariaId);
    Task<Profissional?> BuscarAtivoAsync(int id);
    Task<Profissional?> BuscarDoDonoAsync(int id, int donoId);
    Task AdicionarAsync(Profissional profissional);
    Task SalvarAsync();
}
