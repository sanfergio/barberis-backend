using Barbershop.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class BloqueiosTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task CriarBloqueio_RemoveHorarioDaDisponibilidade()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);

        var resposta = await _barbeiro.PostAsJsonAsync("/api/agenda/bloqueios",
            new { profissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId, dataHoraInicio = "2027-01-12T12:00:00", dataHoraFim = "2027-01-12T13:00:00", motivo = "Almoço" });
        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-12&servicoIds={servicoId}");

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var texto = horarios!.Select(h => h.ToString("HH:mm")).ToList();
        Assert.DoesNotContain("12:00", texto);
        Assert.DoesNotContain("12:30", texto);
        Assert.Contains("13:00", texto);
    }

    [Fact]
    public async Task CriarBloqueio_RecusaSobreposicaoComAgendamento()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(60);
        Assert.Equal(HttpStatusCode.Created, (await _cliente.AgendarAsync(servicoId, "2027-01-13T10:00:00")).StatusCode);

        var resposta = await _barbeiro.PostAsJsonAsync("/api/agenda/bloqueios",
            new { profissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId, dataHoraInicio = "2027-01-13T10:30:00", dataHoraFim = "2027-01-13T11:30:00", motivo = "" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarBloqueio_FimAnteriorAoInicio_Retorna400()
    {
        var resposta = await _barbeiro.PostAsJsonAsync("/api/agenda/bloqueios",
            new { profissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId, dataHoraInicio = "2027-01-14T12:00:00", dataHoraFim = "2027-01-14T11:00:00", motivo = "" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task RemoverBloqueio_LiberaHorario()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var criado = await _barbeiro.PostAsJsonAsync("/api/agenda/bloqueios",
            new { profissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId, dataHoraInicio = "2027-01-15T15:00:00", dataHoraFim = "2027-01-15T16:00:00", motivo = "Folga" });
        var bloqueio = await criado.Content.ReadFromJsonAsync<BloqueioResponse>();

        var remocao = await _barbeiro.DeleteAsync($"/api/agenda/bloqueios/{bloqueio!.Id}");
        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-15&servicoIds={servicoId}");

        Assert.Equal(HttpStatusCode.NoContent, remocao.StatusCode);
        Assert.Contains("15:00", horarios!.Select(h => h.ToString("HH:mm")));
    }

    [Fact]
    public async Task ListarBloqueiosSemana_IncluiBloqueiosDosSeteDias()
    {
        var criado = await _barbeiro.PostAsJsonAsync("/api/agenda/bloqueios",
            new { profissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId, dataHoraInicio = "2027-01-20T15:00:00", dataHoraFim = "2027-01-20T16:00:00", motivo = "Compromisso" });

        var resposta = await _barbeiro.GetFromJsonAsync<List<BloqueioResponse>>(
            "/api/agenda/bloqueios/semana?profissionalId=1&data=2027-01-19");

        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        Assert.Contains(resposta!, bloqueio => bloqueio.Motivo == "Compromisso");
    }
}
