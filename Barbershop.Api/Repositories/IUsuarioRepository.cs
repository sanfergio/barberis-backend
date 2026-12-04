using Barbershop.Api.Models;

namespace Barbershop.Api.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> BuscarPorEmailAsync(string email);
    Task AdicionarAsync(Usuario usuario);
}
