using Barbershop.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class AgendamentosTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task Agendar_CarrinhoComVariosServicos_SomaTotalEDuracao()
    {
        var corte = await _barbeiro.CriarServicoAsync(30);
        var barba = await _barbeiro.CriarServicoAsync(20);

        var resposta = await _cliente.AgendarAsync([corte, barba], "2027-01-18T10:00:00");
        var agendamento = await resposta.Content.ReadFromJsonAsync<AgendamentoResponse>();

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal(2, agendamento!.Servicos.Count);
        Assert.Equal(80, agendamento.Total);
        Assert.Equal(50, agendamento.DuracaoMinutos);
    }

    [Fact]
    public async Task HorariosDisponiveis_RetornaApenasLivres_ConsideraDuracaoServico()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(60);
        var agendamento = await _cliente.AgendarAsync(servicoId, "2027-01-05T10:00:00");
        Assert.Equal(HttpStatusCode.Created, agendamento.StatusCode);

        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-05&servicoIds={servicoId}");

        var texto = horarios!.Select(h => h.ToString("HH:mm")).ToList();
        Assert.DoesNotContain("09:30", texto);
        Assert.DoesNotContain("10:00", texto);
        Assert.DoesNotContain("10:30", texto);
        Assert.Contains("11:00", texto);
    }

    [Fact]
    public async Task HorariosDisponiveis_RespeitaHorarioDeFuncionamento()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(60);

        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-06&servicoIds={servicoId}");

        var texto = horarios!.Select(h => h.ToString("HH:mm")).ToList();
        Assert.Equal("09:00", texto.First());
        Assert.Equal("18:00", texto.Last());
    }

    [Fact]
    public async Task CriarAgendamento_RecusaHorarioOcupado()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        Assert.Equal(HttpStatusCode.Created, (await _cliente.AgendarAsync(servicoId, "2027-01-07T10:00:00")).StatusCode);

        var segundo = await _cliente.AgendarAsync(servicoId, "2027-01-07T10:00:00");

        Assert.Equal(HttpStatusCode.Conflict, segundo.StatusCode);
    }

    [Fact]
    public async Task CriarAgendamento_Concorrente_ApenasUmVence()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var primeiro = await factory.ClienteAsync("(11) 91111-1111");
        var segundo = await factory.ClienteAsync("(11) 92222-2222");

        var respostas = await Task.WhenAll(
            primeiro.AgendarAsync(servicoId, "2027-01-08T14:00:00", "(11) 91111-1111"),
            segundo.AgendarAsync(servicoId, "2027-01-08T14:00:00", "(11) 92222-2222"));

        var codigos = respostas.Select(r => r.StatusCode).OrderBy(c => c).ToList();
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, codigos);
    }

    [Fact]
    public async Task CriarAgendamento_DadosInvalidos_Retorna400()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();

        var resposta = await _cliente.AgendarAsync(servicoId, "2027-01-09T10:00:00", telefone: "abc");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarAgendamento_ForaDoFuncionamento_Retorna400()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(60);

        var resposta = await _cliente.AgendarAsync(servicoId, "2027-01-09T18:30:00");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarAgendamento_ServicoInativo_Retorna404()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var desativado = await _barbeiro.PutAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos/{servicoId}", new ServicoRequest("Corte", 40, 60, false));
        Assert.Equal(HttpStatusCode.OK, desativado.StatusCode);

        var resposta = await _cliente.AgendarAsync(servicoId, "2027-01-10T10:00:00");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarAgendamento_FusoHorarioMantido()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();

        var resposta = await _cliente.AgendarAsync(servicoId, "2027-01-11T09:00:00");
        var agendamento = await resposta.Content.ReadFromJsonAsync<AgendamentoResponse>();

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal(9, agendamento!.DataHoraInicio.Hour);
        Assert.Equal(TimeSpan.FromHours(-3), agendamento.DataHoraInicio.Offset);
    }

    [Fact]
    public async Task CancelarAgendamento_LiberaHorario()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var agendado = await (await _cliente.AgendarAsync(servicoId, "2027-01-12T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();

        var cancelado = await _cliente.PostAsJsonAsync($"/api/agendamentos/{agendado!.Id}/cancelar", new CancelarAgendamentoRequest("(11) 99999-0000"));
        var novo = await _cliente.AgendarAsync(servicoId, "2027-01-12T10:00:00");

        Assert.Equal(HttpStatusCode.OK, cancelado.StatusCode);
        Assert.Equal(HttpStatusCode.Created, novo.StatusCode);
    }

    [Fact]
    public async Task CancelarAgendamento_TelefoneDoTokenDiferente_Retorna403()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var agendado = await (await _cliente.AgendarAsync(servicoId, "2027-01-13T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();

        var resposta = await _cliente.PostAsJsonAsync($"/api/agendamentos/{agendado!.Id}/cancelar", new CancelarAgendamentoRequest("(11) 98888-0000"));

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task CancelarAgendamento_DeOutroCliente_Retorna404()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var outro = await factory.ClienteAsync("(11) 98888-0000");
        var agendado = await (await _cliente.AgendarAsync(servicoId, "2027-01-13T11:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();

        var resposta = await outro.PostAsJsonAsync($"/api/agendamentos/{agendado!.Id}/cancelar", new CancelarAgendamentoRequest("(11) 98888-0000"));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task RemarcarAgendamento_MoveParaNovoHorarioELiberaAntigo()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var agendado = await (await _cliente.AgendarAsync(servicoId, "2027-01-14T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();

        var remarcado = await _cliente.PostAsJsonAsync($"/api/agendamentos/{agendado!.Id}/remarcar", new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-01-14T15:00:00")));
        var antigoLivre = await _cliente.AgendarAsync(servicoId, "2027-01-14T10:00:00");

        Assert.Equal(HttpStatusCode.OK, remarcado.StatusCode);
        Assert.Equal(HttpStatusCode.Created, antigoLivre.StatusCode);
    }

    [Fact]
    public async Task AgendaDoParceiro_ExibeCanceladosRemarcadosENovoHorario()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var cancelado = await (await _cliente.AgendarAsync(servicoId, "2027-03-16T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        var antigo = await (await _cliente.AgendarAsync(servicoId, "2027-03-16T11:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();

        Assert.Equal(HttpStatusCode.OK, (await _cliente.PostAsJsonAsync($"/api/agendamentos/{cancelado!.Id}/cancelar", new CancelarAgendamentoRequest("(11) 99999-0000"))).StatusCode);
        var resposta = await _cliente.PostAsJsonAsync($"/api/agendamentos/{antigo!.Id}/remarcar", new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-03-16T14:00:00")));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var novo = await resposta.Content.ReadFromJsonAsync<AgendamentoResponse>();

        foreach (var rota in new[] { "/api/agenda", "/api/agenda/semana" })
        {
            var lista = await _barbeiro.GetFromJsonAsync<List<AgendamentoResponse>>($"{rota}?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-03-16");
            Assert.Contains(lista!, a => a.Id == cancelado.Id && a.Status == "cancelado");
            Assert.Contains(lista!, a => a.Id == antigo.Id && a.Status == "remarcado");
            Assert.Contains(lista!, a => a.Id == novo!.Id && a.Status == "confirmado");
        }

        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-03-16&servicoIds={servicoId}");
        Assert.Contains(horarios!, h => h.Hour == 10);
        Assert.Contains(horarios!, h => h.Hour == 11);
        Assert.DoesNotContain(horarios!, h => h.Hour == 14 && h.Minute == 0);
    }

    [Fact]
    public async Task RemarcarAgendamento_HorarioOcupado_Retorna409()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var agendado = await (await _cliente.AgendarAsync(servicoId, "2027-01-15T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        await _cliente.AgendarAsync(servicoId, "2027-01-15T15:00:00");

        var resposta = await _cliente.PostAsJsonAsync($"/api/agendamentos/{agendado!.Id}/remarcar", new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-01-15T15:00:00")));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task ListarDoCliente_RetornaAgendamentosFuturosDoTelefone()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();
        var cliente = await factory.ClienteAsync("(11) 97777-0000");
        await cliente.AgendarAsync(servicoId, "2027-01-16T10:00:00", "(11) 97777-0000");

        var lista = await cliente.GetFromJsonAsync<List<AgendamentoResponse>>("/api/agendamentos");

        Assert.Single(lista!);
    }
}
