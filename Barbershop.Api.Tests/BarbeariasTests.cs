using Barbershop.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class BarbeariasTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task Buscar_FiltraPeloRaioEmKm()
    {
        var distante = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Barbearia Distante", "distante", "Rua longe", -22.95, -43.2));
        var distanteId = (await distante.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;

        var resposta = await _cliente.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias?latitude=-22.9069&longitude=-43.1094&raioKm=5");

        Assert.Contains(resposta!, b => b.Id == BarbeariaWebApplicationFactory.BarbeariaSeedId);
        Assert.DoesNotContain(resposta!, b => b.Id == distanteId);
    }

    [Fact]
    public async Task Buscar_RaioZeroOuNegativo_Retorna400()
    {
        var resposta = await _cliente.GetAsync("/api/barbearias?latitude=-22.9&longitude=-43.1&raioKm=0");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarBarbearia_NicknameDuplicado_Retorna409()
    {
        var resposta = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Outra", "@barbeariacentral", "Rua outra", -22.9, -43.1));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task DetalharPorNickname_AceitaArrobaEMaiusculas()
    {
        var resposta = await _cliente.GetFromJsonAsync<BarbeariaDetalheResponse>("/api/barbearias/apelido/@BarbeariaCentral");

        Assert.Equal(BarbeariaWebApplicationFactory.BarbeariaSeedId, resposta!.Id);
        Assert.Equal("barbeariacentral", resposta.Nickname);
    }

    [Fact]
    public async Task AtualizarPerfil_HorarioDeFuncionamentoRestringeAgenda()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var perfil = new BarbeariaPerfilRequest("barbeariacentral", "Descrição", "Rua nova", "10:00", "12:00");

        var atualizacao = await _barbeiro.PutAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}", perfil);
        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-12&servicoIds={servicoId}");

        Assert.Equal(HttpStatusCode.NoContent, atualizacao.StatusCode);
        Assert.Equal(10, horarios!.First().Hour);
        Assert.Equal(11, horarios!.Last().Hour);
        Assert.Equal(30, horarios!.Last().Minute);
    }

    [Fact]
    public async Task CriarPacote_ComposicaoAparecenaListaDeServicos()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);

        var criacao = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos", new ServicoRequest("Combo teste", 60, 60, true, true, [servicoId]));
        var lista = await _cliente.GetFromJsonAsync<List<ServicoResponse>>($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos");

        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        Assert.Contains(lista!, s => s.Nome == "Combo teste" && s.EhPacote && s.ServicoIds.Contains(servicoId));
    }
}
