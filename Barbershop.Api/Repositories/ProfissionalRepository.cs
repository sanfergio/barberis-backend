using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public class ProfissionalRepository(AppDbContext db) : IProfissionalRepository
{
    public Task<List<Profissional>> ListarAtivosAsync() =>
        db.Profissionais.Where(p => p.Ativo).ToListAsync();

    public Task<List<Profissional>> ListarAtivosDaBarbeariaAsync(int barbeariaId) =>
        db.Profissionais.Where(p => p.BarbeariaId == barbeariaId && p.Ativo).ToListAsync();

    public Task<Profissional?> BuscarAtivoAsync(int id) =>
        db.Profissionais.FirstOrDefaultAsync(p => p.Id == id && p.Ativo);

    public Task<Profissional?> BuscarDoDonoAsync(int id, int donoId) =>
        db.Profissionais.FirstOrDefaultAsync(p => p.Id == id && p.Barbearia.BarbeiroId == donoId);

    public async Task AdicionarAsync(Profissional profissional)
    {
        db.Profissionais.Add(profissional);
        await db.SaveChangesAsync();
    }

    public async Task SalvarAsync() => await db.SaveChangesAsync();
}
