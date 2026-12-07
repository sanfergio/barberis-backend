using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public interface IAvaliacaoRepository
{
    Task<List<AvaliacaoResponse>> ListarAsync(int barbeariaId, CancellationToken cancellationToken);
    Task<AvaliacaoResponse?> BuscarAsync(int barbeariaId, int id, CancellationToken cancellationToken);
    Task<Dictionary<int, ResumoAvaliacoes>> ResumosAsync(CancellationToken cancellationToken);
    Task<string?> NomeClienteAsync(int id, CancellationToken cancellationToken);
    Task<string?> NomeProfissionalAsync(int id, int barbeariaId, CancellationToken cancellationToken);
    Task AdicionarAsync(Avaliacao avaliacao, CancellationToken cancellationToken);
}

public class AvaliacaoRepository(AppDbContext db) : IAvaliacaoRepository
{
    private IQueryable<Avaliacao> Consulta(int barbeariaId) =>
        db.Avaliacoes.AsNoTracking().Where(a => a.BarbeariaId == barbeariaId && a.Barbearia.AdsStatus)
            .OrderByDescending(a => a.Id);

    private static IQueryable<AvaliacaoResponse> Projetar(IQueryable<Avaliacao> consulta) =>
        consulta.Select(a => new AvaliacaoResponse(a.Id, a.Cliente.Nome, a.ProfissionalId, a.Profissional.Nome, a.Nota, a.Comentario, a.CriadaEm));

    public Task<List<AvaliacaoResponse>> ListarAsync(int barbeariaId, CancellationToken cancellationToken) =>
        Projetar(Consulta(barbeariaId)).ToListAsync(cancellationToken);

    public Task<AvaliacaoResponse?> BuscarAsync(int barbeariaId, int id, CancellationToken cancellationToken) =>
        Projetar(Consulta(barbeariaId).Where(a => a.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<Dictionary<int, ResumoAvaliacoes>> ResumosAsync(CancellationToken cancellationToken) =>
        await db.Avaliacoes.AsNoTracking().Where(a => a.Barbearia.AdsStatus)
            .GroupBy(a => a.BarbeariaId)
            .Select(g => new ResumoAvaliacoes(g.Key, g.Average(a => (double)a.Nota), g.Count()))
            .ToDictionaryAsync(a => a.BarbeariaId, cancellationToken);

    public Task<string?> NomeClienteAsync(int id, CancellationToken cancellationToken) =>
        db.Clientes.Where(c => c.Id == id).Select(c => c.Nome).FirstOrDefaultAsync(cancellationToken);

    public Task<string?> NomeProfissionalAsync(int id, int barbeariaId, CancellationToken cancellationToken) =>
        db.Profissionais.Where(p => p.Id == id && p.BarbeariaId == barbeariaId && p.Ativo)
            .Select(p => p.Nome).FirstOrDefaultAsync(cancellationToken);

    public async Task AdicionarAsync(Avaliacao avaliacao, CancellationToken cancellationToken)
    {
        db.Avaliacoes.Add(avaliacao);
        await db.SaveChangesAsync(cancellationToken);
    }
}
