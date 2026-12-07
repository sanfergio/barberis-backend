using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public interface IClienteRepository
{
    Task<Cliente?> BuscarPorEmailAsync(string email);
    Task AdicionarAsync(Cliente cliente);
}

public class ClienteRepository(AppDbContext db) : IClienteRepository
{
    public Task<Cliente?> BuscarPorEmailAsync(string email) =>
        db.Clientes.FirstOrDefaultAsync(c => c.Email == email);

    public async Task AdicionarAsync(Cliente cliente)
    {
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
    }
}
