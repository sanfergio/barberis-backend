using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public interface ICodigoAutenticacaoRepository
{
    Task AdicionarAsync(CodigoAutenticacao codigo);
    Task<bool> ExisteValidoAsync(string email, string codigo, DateTime agoraUtc);
    Task RemoverDoEmailAsync(string email);
}

public class CodigoAutenticacaoRepository(AppDbContext db) : ICodigoAutenticacaoRepository
{
    public async Task AdicionarAsync(CodigoAutenticacao codigo)
    {
        db.CodigosAutenticacao.Add(codigo);
        await db.SaveChangesAsync();
    }

    public Task<bool> ExisteValidoAsync(string email, string codigo, DateTime agoraUtc) =>
        db.CodigosAutenticacao.AnyAsync(c => c.Email == email && c.Codigo == codigo && c.ExpiraEmUtc > agoraUtc);

    public Task RemoverDoEmailAsync(string email) =>
        db.CodigosAutenticacao.Where(c => c.Email == email).ExecuteDeleteAsync();
}
