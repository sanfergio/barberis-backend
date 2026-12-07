using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Barbershop.Api.Repositories;

public interface ICodigoAutenticacaoRepository
{
    Task SubstituirAsync(CodigoAutenticacao codigo);
    Task<bool> ExisteValidoAsync(string papel, string email, string codigo, DateTime agoraUtc);
    Task RemoverAsync(string papel, string email);
}

public class CodigoAutenticacaoRepository(AppDbContext db) : ICodigoAutenticacaoRepository
{
    public async Task SubstituirAsync(CodigoAutenticacao codigo)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await db.CodigosAutenticacao
            .Where(c => c.Papel == codigo.Papel && c.Email == codigo.Email)
            .ExecuteDeleteAsync();
        db.CodigosAutenticacao.Add(codigo);
        await db.SaveChangesAsync();
        await transacao.CommitAsync();
    }

    public Task<bool> ExisteValidoAsync(string papel, string email, string codigo, DateTime agoraUtc) =>
        db.CodigosAutenticacao.AnyAsync(c =>
            c.Papel == papel && c.Email == email && c.Codigo == codigo && c.ExpiraEmUtc > agoraUtc);

    public Task RemoverAsync(string papel, string email) =>
        db.CodigosAutenticacao.Where(c => c.Papel == papel && c.Email == email).ExecuteDeleteAsync();
}
