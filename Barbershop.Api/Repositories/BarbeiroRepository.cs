using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public interface IBarbeiroRepository
{
    Task<Barbeiro?> BuscarPorEmailAsync(string email);
    Task AdicionarAsync(Barbeiro barbeiro);
}

public class BarbeiroRepository(AppDbContext db) : IBarbeiroRepository
{
    public Task<Barbeiro?> BuscarPorEmailAsync(string email) =>
        db.Barbeiros.FirstOrDefaultAsync(b => b.Email == email);

    public async Task AdicionarAsync(Barbeiro barbeiro)
    {
        db.Barbeiros.Add(barbeiro);
        await db.SaveChangesAsync();
    }
}
