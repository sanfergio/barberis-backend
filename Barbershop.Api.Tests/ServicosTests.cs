using Barbershop.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class ServicosTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task CriarServico_ValidaDuracao_Retorna400()
    {
        var resposta = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos", new ServicoRequest("Corte", 40, 5));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarServico_DesativadoNaoAparecaNaLista()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();

        await _barbeiro.PutAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos/{servicoId}", new ServicoRequest("Corte", 40, 60, false));
        var lista = await _cliente.GetFromJsonAsync<List<ServicoResponse>>($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos");

        Assert.DoesNotContain(lista!, s => s.Id == servicoId);
    }
}
