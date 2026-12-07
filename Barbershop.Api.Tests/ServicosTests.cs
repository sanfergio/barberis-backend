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

    [Fact]
    public async Task EditarPacoteERemoverItens_PreservaComposicaoEExigeDono()
    {
        var barbeariaId = BarbeariaWebApplicationFactory.BarbeariaSeedId;
        var a = await _barbeiro.CriarServicoAsync();
        var b = await _barbeiro.CriarServicoAsync();
        var c = await _barbeiro.CriarServicoAsync();
        var criada = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{barbeariaId}/servicos", new ServicoRequest("Pacote", 70, 60, true, true, [a, b]));
        var pacote = (await criada.Content.ReadFromJsonAsync<ServicoResponse>())!;
        var caminho = $"/api/barbearias/{barbeariaId}/servicos";

        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.DeleteAsync($"{caminho}/{a}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _barbeiro.DeleteAsync($"{caminho}/{a}")).StatusCode);
        var editada = await _barbeiro.PutAsJsonAsync($"{caminho}/{pacote.Id}", new ServicoRequest("Pacote editado", 80, 90, true, true, [a, c]));
        Assert.Equal(HttpStatusCode.OK, editada.StatusCode);
        var resultado = (await editada.Content.ReadFromJsonAsync<ServicoResponse>())!;
        Assert.Equal("Pacote editado", resultado.Nome);
        Assert.Equal(new[] { a, c }.Order(), resultado.ServicoIds.Order());
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"{caminho}/{b}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _barbeiro.DeleteAsync($"{caminho}/{a}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"{caminho}/{pacote.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"{caminho}/{a}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _barbeiro.DeleteAsync($"{caminho}/{a}")).StatusCode);
    }

    [Fact]
    public async Task EditarERemoverServico_MantemDadosDoAgendamento()
    {
        var barbeariaId = BarbeariaWebApplicationFactory.BarbeariaSeedId;
        var profissional = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{barbeariaId}/profissionais", new ProfissionalRequest("Profissional"));
        var profissionalId = (await profissional.Content.ReadFromJsonAsync<ProfissionalResponse>())!.Id;
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var agenda = await _cliente.PostAsJsonAsync("/api/agendamentos", new AgendamentoRequest("Cliente", "(11) 99999-0000", profissionalId, [servicoId], DateTime.Today.AddDays(30).AddHours(10)));
        Assert.Equal(HttpStatusCode.Created, agenda.StatusCode);
        var id = (await agenda.Content.ReadFromJsonAsync<AgendamentoResponse>())!.Id;
        var caminho = $"/api/barbearias/{barbeariaId}/servicos/{servicoId}";

        Assert.Equal(HttpStatusCode.OK, (await _barbeiro.PutAsJsonAsync(caminho, new ServicoRequest("Novo nome", 90, 60))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync(caminho)).StatusCode);
        var agendamentos = (await _cliente.GetFromJsonAsync<List<AgendamentoResponse>>("/api/agendamentos"))!;
        var preservado = Assert.Single(agendamentos, a => a.Id == id);
        var item = Assert.Single(preservado.Servicos);
        Assert.Equal("Corte", item.Nome);
        Assert.Equal(40, item.Preco);
        Assert.Equal(30, item.DuracaoMinutos);
    }
}
