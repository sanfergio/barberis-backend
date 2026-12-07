using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public class ServicoRepository(AppDbContext db) : IServicoRepository
{
    public Task<List<Servico>> ListarAtivosDaBarbeariaAsync(int barbeariaId) =>
        db.Servicos.Include(s => s.ItensDoPacote).Where(s => s.BarbeariaId == barbeariaId && s.Ativo).ToListAsync();

    public Task<List<Servico>> ListarAtivosPorIdsAsync(int barbeariaId, List<int> ids) =>
        db.Servicos.Where(s => s.BarbeariaId == barbeariaId && s.Ativo && ids.Contains(s.Id)).ToListAsync();

    public Task<Servico?> BuscarAtivoDaBarbeariaAsync(int id, int barbeariaId) =>
        db.Servicos.FirstOrDefaultAsync(s => s.Id == id && s.Ativo && s.BarbeariaId == barbeariaId);

    public Task<Servico?> BuscarDaBarbeariaAsync(int id, int barbeariaId) =>
        db.Servicos.Include(s => s.ItensDoPacote).FirstOrDefaultAsync(s => s.Id == id && s.BarbeariaId == barbeariaId);

    public Task<bool> TemPacoteAtivoAsync(int barbeariaId, int servicoId) =>
        db.Servicos.AnyAsync(s => s.BarbeariaId == barbeariaId && s.Ativo && s.EhPacote && s.ItensDoPacote.Any(i => i.ServicoId == servicoId));

    public async Task AdicionarAsync(Servico servico)
    {
        db.Servicos.Add(servico);
        await db.SaveChangesAsync();
    }

    public async Task SalvarAsync() => await db.SaveChangesAsync();
}
