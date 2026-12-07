using Barbershop.Api.Models;

namespace Barbershop.Api.Repositories;

public interface IBarbeariaRepository
{
    Task<List<Barbearia>> ListarAsync();
    Task<List<Barbearia>> ListarDoDonoAsync(int donoId);
    Task<Barbearia?> BuscarAsync(int id);
    Task<Barbearia?> BuscarPublicadaAsync(int id);
    Task<Barbearia?> BuscarComPerfilAsync(int id);
    Task<Barbearia?> BuscarPorNicknameAsync(string nickname);
    Task<Barbearia?> BuscarComPerfilPorNicknameAsync(string nickname);
    Task<Barbearia?> BuscarDoDonoAsync(int id, int donoId);
    Task<Barbearia?> BuscarDoDonoComImagensAsync(int id, int donoId);
    Task AdicionarAsync(Barbearia barbearia);
    Task AdicionarImagemAsync(ImagemBarbearia imagem);
    Task RemoverImagemAsync(ImagemBarbearia imagem);
    Task SalvarAsync();
}
