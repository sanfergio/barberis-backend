using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Barbershop.Api.Tests;

public class NotificacoesAgendamentoTests
{
    [Fact]
    public async Task TemplateDeEmail_RecebeConteudoEHorarioAnterior()
    {
        var handler = new EmailHandler();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailJs:ReminderTemplateId"] = "template_kouycqj"
        }).Build();
        var email = new EmailJsService(new HttpClient(handler), config);
        await email.EnviarLembreteAsync(new LembreteEmail("cliente@teste.local", "Cliente", "Barbearia", "Profissional", "novo", "Corte", "Agendamento remarcado", "Novo horário", "anterior"));
        using var json = JsonDocument.Parse(handler.Corpo!);
        Assert.Equal("template_kouycqj", json.RootElement.GetProperty("template_id").GetString());
        var parametros = json.RootElement.GetProperty("template_params");
        Assert.Equal("Agendamento remarcado", parametros.GetProperty("titulo").GetString());
        Assert.Equal("Novo horário", parametros.GetProperty("mensagem").GetString());
        Assert.Equal("anterior", parametros.GetProperty("data_hora_anterior").GetString());
        Assert.Equal("novo", parametros.GetProperty("data_hora").GetString());
    }

    [Fact]
    public async Task CancelamentoERemarcacao_GeramEmailsComReenvioAposFalha()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        var endereco = $"{Guid.NewGuid():N}@teste.com";
        using var cliente = await factory.ClienteAsync(email: endereco);
        var servico = await barbeiro.CriarServicoAsync();
        var primeiro = await (await cliente.AgendarAsync(servico, "2027-02-01T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        var segundo = await (await cliente.AgendarAsync(servico, "2027-02-02T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(primeiro);
        Assert.NotNull(segundo);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync($"/api/agendamentos/{primeiro.Id}/cancelar", new CancelarAgendamentoRequest("(11) 99999-0000"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync($"/api/agendamentos/{segundo.Id}/remarcar", new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-02-02T15:00:00")))).StatusCode);

        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var email = new EmailComFalha();
        var worker = new LembreteAgendamentoService(db, email, escopo.ServiceProvider.GetRequiredService<TimeZoneInfo>(), NullLogger<LembreteAgendamentoService>.Instance);
        Assert.Equal(1, await worker.EnviarPendentesAsync());
        Assert.Equal(1, await worker.EnviarPendentesAsync());
        Assert.Equal(0, await worker.EnviarPendentesAsync());
        Assert.Equal(2, email.Enviados.Count);
        Assert.All(email.Enviados, item => Assert.Equal(endereco, item.Email));
        var cancelamento = Assert.Single(email.Enviados, e => e.Titulo == "Agendamento cancelado");
        Assert.Equal("01/02/2027 às 10:00", cancelamento.DataHora);
        var remarcacao = Assert.Single(email.Enviados, e => e.Titulo == "Agendamento remarcado");
        Assert.Equal("02/02/2027 às 10:00", remarcacao.DataHoraAnterior);
        Assert.Equal("02/02/2027 às 15:00", remarcacao.DataHora);
    }

    [Fact]
    public async Task RemarcacaoComConflito_NaoRegistraNotificacao()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        using var cliente = await factory.ClienteAsync();
        var servico = await barbeiro.CriarServicoAsync();
        var agendado = await (await cliente.AgendarAsync(servico, "2027-02-03T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        await cliente.AgendarAsync(servico, "2027-02-03T15:00:00");
        Assert.NotNull(agendado);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync($"/api/agendamentos/{agendado.Id}/remarcar", new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-02-03T15:00:00")))).StatusCode);
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.NotificacoesAgendamento.AnyAsync());
    }

    private sealed class EmailComFalha : IEmailService
    {
        public List<LembreteEmail> Enviados { get; } = [];
        private bool falhar = true;
        public Task EnviarCodigoAsync(string email, string codigo) => Task.CompletedTask;
        public Task EnviarLembreteAsync(LembreteEmail lembrete)
        {
            if (falhar)
            {
                falhar = false;
                throw new HttpRequestException("Falha simulada");
            }
            Enviados.Add(lembrete);
            return Task.CompletedTask;
        }
    }

    private sealed class EmailHandler : HttpMessageHandler
    {
        public string? Corpo { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Corpo = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
