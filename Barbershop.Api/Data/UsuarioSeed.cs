using Barbershop.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Data;

public class UsuarioSeed(AppDbContext db, IPasswordHasher<Usuario> hasher, IConfiguration configuracao) : IUsuarioSeed
{
    public async Task GarantirBarbeiroAsync()
    {
        var email = configuracao["Barbeiro:Email"]?.Trim().ToLowerInvariant();
        var senha = configuracao["Barbeiro:Senha"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(senha) || await db.Usuarios.AnyAsync(u => u.Email == email))
        {
            return;
        }

        var barbeiro = new Usuario
        {
            Nome = configuracao["Barbeiro:Nome"] ?? "Barbeiro",
            Email = email,
            Papel = Papeis.Barbeiro
        };
        barbeiro.SenhaHash = hasher.HashPassword(barbeiro, senha);
        db.Usuarios.Add(barbeiro);
        await db.SaveChangesAsync();

        var barbearia = new Barbearia
        {
            Nome = "Barbearia Central",
            Nickname = "barbeariacentral",
            Descricao = "Barbearia de demonstração no centro de Icaraí.",
            Endereco = "Icaraí, Niterói - RJ",
            Latitude = -22.9069,
            Longitude = -43.1094,
            DonoId = barbeiro.Id
        };
        db.Barbearias.Add(barbearia);
        await db.SaveChangesAsync();

        db.Profissionais.Add(new Profissional { BarbeariaId = barbearia.Id, Nome = "Carlos" });
        var corte = new Servico { BarbeariaId = barbearia.Id, Nome = "Corte", Preco = 40, DuracaoMinutos = 40 };
        var barba = new Servico { BarbeariaId = barbearia.Id, Nome = "Barba", Preco = 25, DuracaoMinutos = 30 };
        var pacote = new Servico
        {
            BarbeariaId = barbearia.Id,
            Nome = "Corte + Barba",
            Preco = 55,
            DuracaoMinutos = 70,
            EhPacote = true,
            ItensDoPacote = [new PacoteItem { Servico = corte }, new PacoteItem { Servico = barba }]
        };
        db.Servicos.AddRange(corte, barba, pacote);
        await db.SaveChangesAsync();
    }
}
