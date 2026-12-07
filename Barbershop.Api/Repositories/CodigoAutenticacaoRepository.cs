using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Barbershop.Api.Repositories;

public interface ICodigoAutenticacaoRepository
{
    Task SubstituirAsync(CodigoAutenticacao codigo);
    Task<bool> ConsumirValidoAsync(string papel, string email, string codigo, DateTime agoraUtc, int maxTentativas);
    Task RegistrarTentativaFalhaAsync(string papel, string email, DateTime agoraUtc, int maxTentativas);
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

    public async Task<bool> ConsumirValidoAsync(string papel, string email, string codigo, DateTime agoraUtc, int maxTentativas) =>
        await db.CodigosAutenticacao
            .Where(c => c.Papel == papel && c.Email == email && c.Codigo == codigo
                && c.ExpiraEmUtc > agoraUtc && c.TentativasFalhas < maxTentativas)
            .ExecuteDeleteAsync() > 0;

    public async Task RegistrarTentativaFalhaAsync(string papel, string email, DateTime agoraUtc, int maxTentativas)
    {
        var desafios = db.CodigosAutenticacao.Where(c =>
            c.Papel == papel && c.Email == email && c.ExpiraEmUtc > agoraUtc
            && c.TentativasFalhas < maxTentativas);
        await desafios.ExecuteUpdateAsync(atualizacao =>
            atualizacao.SetProperty(c => c.TentativasFalhas, c => c.TentativasFalhas + 1));
        await db.CodigosAutenticacao.Where(c =>
            c.Papel == papel && c.Email == email && c.TentativasFalhas >= maxTentativas)
            .ExecuteDeleteAsync();
    }

    public Task RemoverAsync(string papel, string email) =>
        db.CodigosAutenticacao.Where(c => c.Papel == papel && c.Email == email).ExecuteDeleteAsync();
}
