using System.Net;
using System.Net.Http.Json;
using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Barbershop.Api.Tests;

public class AvaliacoesTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    [Fact]
    public async Task Avaliacoes_ExigemLoginExibemComentariosEAtualizamMedia()
    {
        var parceiro = await factory.BarbeiroAsync();
        var cliente = await factory.ClienteAsync();
        var anonimo = factory.CreateClient();
        var id = BarbeariaWebApplicationFactory.BarbeariaSeedId;
        var url = $"/api/barbearias/{id}/avaliacoes";
        var inicial = await anonimo.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias");
        Assert.Null(inicial!.Single(b => b.Id == id).MediaAvaliacoes);
        Assert.Empty((await anonimo.GetFromJsonAsync<List<AvaliacaoResponse>>(url))!);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.PostAsJsonAsync(url, new AvaliacaoRequest(1, 5, "Ótimo"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await parceiro.PostAsJsonAsync(url, new AvaliacaoRequest(1, 5, "Ótimo"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(999999, 5, "Ótimo"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 0, "Ruim"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 6, "Ruim"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 4, "   "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 4, new string('a', 501)))).StatusCode);
        var criada = await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 5, " Muito bom "));
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var primeira = (await criada.Content.ReadFromJsonAsync<AvaliacaoResponse>())!;
        Assert.Equal("Cliente", primeira.Autor);
        Assert.Equal("Carlos", primeira.Profissional);
        Assert.Equal("Muito bom", primeira.Comentario);
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(criada.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 3, "Bom"))).StatusCode);
        var publicas = (await anonimo.GetFromJsonAsync<List<AvaliacaoResponse>>(url))!;
        Assert.Equal(2, publicas.Count);
        Assert.Contains(publicas, a => a.Profissional == "Carlos" && a.Nota == 3);
        var anuncios = (await anonimo.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias"))!;
        Assert.Equal(4, anuncios.Single(b => b.Id == id).MediaAvaliacoes);
        Assert.Equal(2, anuncios.Single(b => b.Id == id).QuantidadeAvaliacoes);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync("/api/barbearias/999999/avaliacoes")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.PostAsJsonAsync("/api/barbearias/999999/avaliacoes", new AvaliacaoRequest(1, 5, "Ótimo"))).StatusCode);
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var barbearia = (await db.Barbearias.FindAsync(id))!;
        var outra = new Barbearia { Nome = "Outra", Nickname = "outra", BarbeiroId = barbearia.BarbeiroId };
        db.Barbearias.Add(outra);
        await db.SaveChangesAsync();
        var profissional = new Profissional { Nome = "Outro", BarbeariaId = outra.Id };
        db.Profissionais.Add(profissional);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(profissional.Id, 5, "Ótimo"))).StatusCode);
        await Assert.ThrowsAsync<DbUpdateException>(async () =>
        {
            db.Avaliacoes.Add(new Avaliacao { BarbeariaId = id, ProfissionalId = profissional.Id, ClienteId = 1, Nota = 5, Comentario = "Bom", CriadaEm = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        });
        db.ChangeTracker.Clear();
        barbearia = (await db.Barbearias.FindAsync(id))!;
        barbearia.EnderecoValidado = false;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(criada.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.PostAsJsonAsync(url, new AvaliacaoRequest(1, 5, "Ótimo"))).StatusCode);
    }
}
