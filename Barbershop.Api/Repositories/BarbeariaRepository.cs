using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public class BarbeariaRepository(AppDbContext db) : IBarbeariaRepository
{
    public Task<List<Barbearia>> ListarAsync() => db.Barbearias.Include(b => b.Imagens).Where(b => b.AdsStatus).ToListAsync();

    public Task<List<Barbearia>> ListarDoDonoAsync(int donoId) =>
        db.Barbearias.Where(b => b.BarbeiroId == donoId).ToListAsync();

    public Task<Barbearia?> BuscarAsync(int id) =>
        db.Barbearias.FirstOrDefaultAsync(b => b.Id == id);

    public Task<Barbearia?> BuscarPublicadaAsync(int id) =>
        db.Barbearias.FirstOrDefaultAsync(b => b.Id == id && b.AdsStatus);

    public Task<Barbearia?> BuscarComPerfilAsync(int id) =>
        db.Barbearias
            .Include(b => b.Imagens)
            .FirstOrDefaultAsync(b => b.Id == id);

    public Task<Barbearia?> BuscarPorNicknameAsync(string nickname) =>
        db.Barbearias.FirstOrDefaultAsync(b => b.Nickname == nickname);

    public Task<Barbearia?> BuscarComPerfilPorNicknameAsync(string nickname) =>
        db.Barbearias
            .Include(b => b.Imagens)
            .FirstOrDefaultAsync(b => b.Nickname == nickname);

    public Task<Barbearia?> BuscarDoDonoAsync(int id, int donoId) =>
        db.Barbearias.FirstOrDefaultAsync(b => b.Id == id && b.BarbeiroId == donoId);

    public Task<Barbearia?> BuscarDoDonoComImagensAsync(int id, int donoId) =>
        db.Barbearias.Include(b => b.Imagens).FirstOrDefaultAsync(b => b.Id == id && b.BarbeiroId == donoId);

    public async Task AdicionarAsync(Barbearia barbearia)
    {
        db.Barbearias.Add(barbearia);
        await db.SaveChangesAsync();
    }

    public async Task AdicionarImagemAsync(ImagemBarbearia imagem)
    {
        db.ImagensBarbearia.Add(imagem);
        await db.SaveChangesAsync();
    }

    public async Task RemoverImagemAsync(ImagemBarbearia imagem)
    {
        db.ImagensBarbearia.Remove(imagem);
        await db.SaveChangesAsync();
    }

    public async Task SalvarAsync() => await db.SaveChangesAsync();
}
