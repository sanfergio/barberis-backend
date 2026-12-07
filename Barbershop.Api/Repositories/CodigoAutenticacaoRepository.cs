using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public interface ICodigoAutenticacaoRepository
{
    Task AdicionarAsync(CodigoAutenticacao codigo);
    Task<bool> ExisteValidoAsync(string papel, string email, string codigo, DateTime agoraUtc);
    Task RemoverAsync(string papel, string email);
}

public class CodigoAutenticacaoRepository(AppDbContext db) : ICodigoAutenticacaoRepository
{
    public async Task AdicionarAsync(CodigoAutenticacao codigo)
    {
        db.CodigosAutenticacao.Add(codigo);
        await db.SaveChangesAsync();
    }

    public Task<bool> ExisteValidoAsync(string papel, string email, string codigo, DateTime agoraUtc) =>
        db.CodigosAutenticacao.AnyAsync(c =>
            c.Papel == papel && c.Email == email && c.Codigo == codigo && c.ExpiraEmUtc > agoraUtc);

    public Task RemoverAsync(string papel, string email) =>
        db.CodigosAutenticacao.Where(c => c.Papel == papel && c.Email == email).ExecuteDeleteAsync();
}
