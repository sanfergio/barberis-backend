using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Net.Http.Headers;
using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Barbershop.Api.Tests;

public class NotificacoesAgendamentoTests
{
    [Fact]
    public void Fluxo_SeparaPapeisMesmoQuandoOsIdsCoincidem()
    {
        var eventos = new NotificacoesEventos();
        var parceiro = eventos.Inscrever(Papeis.Barbeiro, 1);
        var cliente = eventos.Inscrever(Papeis.Cliente, 1);
        eventos.Publicar(Papeis.Cliente, 1);
        Assert.True(cliente.Leitor.TryRead(out _));
        Assert.False(parceiro.Leitor.TryRead(out _));
        eventos.Remover(parceiro.Id);
        eventos.Remover(cliente.Id);
    }

    [Fact]
    public async Task Agendamento_AcionaWorkerEEnviaParaClienteEParceiro()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        var endereco = $"{Guid.NewGuid():N}@teste.com";
        using var cliente = await factory.ClienteAsync(email: endereco);
        var servico = await barbeiro.CriarServicoAsync();
        var worker = new LembreteAgendamentoWorker(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<NotificacoesEventos>(),
            NullLogger<LembreteAgendamentoWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        try
        {
            Assert.Equal(HttpStatusCode.Created, (await cliente.AgendarAsync(servico, "2027-02-06T10:00:00")).StatusCode);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            while (factory.Lembretes.Count < 2)
                await Task.Delay(50, timeout.Token);
            Assert.Contains(factory.Lembretes, e => e.Email == endereco && e.Titulo == "Agendamento confirmado");
            Assert.Contains(factory.Lembretes, e => e.Email == BarbeariaWebApplicationFactory.EmailBarbeiro && e.Titulo == "Agendamento confirmado");
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
            worker.Dispose();
        }
    }

    [Fact]
    public async Task FluxoAutenticado_EnviaEventoDepoisDoAgendamento()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        using var cliente = await factory.ClienteAsync();
        var servico = await barbeiro.CriarServicoAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var resposta = await barbeiro.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/notificacoes/fluxo"), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        resposta.EnsureSuccessStatusCode();
        Assert.Equal("text/event-stream", resposta.Content.Headers.ContentType!.MediaType);
        using var leitor = new StreamReader(await resposta.Content.ReadAsStreamAsync(timeout.Token));
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal("", await leitor.ReadLineAsync(timeout.Token));
        var criacao = await cliente.AgendarAsync(servico, "2027-02-05T10:00:00");
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var agendamento = await criacao.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal("", await leitor.ReadLineAsync(timeout.Token));
        var remarcacao = await cliente.PostAsJsonAsync($"/api/agendamentos/{agendamento!.Id}/remarcar",
            new RemarcarAgendamentoRequest("(11) 99999-0000", DateTime.Parse("2027-02-05T15:00:00")));
        Assert.Equal(HttpStatusCode.OK, remarcacao.StatusCode);
        var remarcado = await remarcacao.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal("", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync($"/api/agendamentos/{remarcado!.Id}/cancelar",
            new CancelarAgendamentoRequest("(11) 99999-0000"))).StatusCode);
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
    }

    [Fact]
    public async Task Eventos_NotificamParceiroEIsolamOutrasContas()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        using var cliente = await factory.ClienteAsync();
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var outroEmail = $"{Guid.NewGuid():N}@teste.com";
        db.Barbeiros.Add(new Barbeiro { Nome = "Outro", Email = outroEmail });
        await db.SaveChangesAsync();
        using var outro = factory.CreateClient();
        var codigo = await factory.SolicitarCodigoAsync(outro, outroEmail, "barbeiro/login");
        var login = await outro.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(outroEmail, codigo));
        login.EnsureSuccessStatusCode();
        outro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);

        var eventos = escopo.ServiceProvider.GetRequiredService<NotificacoesEventos>();
        var donoId = await db.Barbeiros.Where(b => b.Email == BarbeariaWebApplicationFactory.EmailBarbeiro).Select(b => b.Id).SingleAsync();
        var outroId = await db.Barbeiros.Where(b => b.Email == outroEmail).Select(b => b.Id).SingleAsync();
        var inscricao = eventos.Inscrever(Papeis.Barbeiro, donoId);
        var privada = eventos.Inscrever(Papeis.Barbeiro, outroId);
        var servico = await barbeiro.CriarServicoAsync();
        var agendado = await (await cliente.AgendarAsync(servico, "2027-02-04T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(agendado);
        Assert.True(inscricao.Leitor.TryRead(out _));
        Assert.False(privada.Leitor.TryRead(out _));
        var lista = await barbeiro.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes");
        var evento = Assert.Single(lista!);
        Assert.Equal("confirmado", evento.Tipo);
        Assert.False(evento.Lida);
        Assert.Empty((await outro.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/notificacoes/lembretes")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outro.PostAsync($"/api/notificacoes/{evento.Id}/lida", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await barbeiro.PostAsync($"/api/notificacoes/{evento.Id}/lida", null)).StatusCode);
        Assert.True(Assert.Single((await barbeiro.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!).Lida);
        Assert.False(Assert.Single((await cliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!).Lida);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync($"/api/notificacoes/{evento.Id}/lida", null)).StatusCode);
        Assert.True(Assert.Single((await cliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!).Lida);

        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync($"/api/agendamentos/{agendado.Id}/cancelar", new CancelarAgendamentoRequest("(11) 99999-0000"))).StatusCode);
        lista = await barbeiro.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes");
        Assert.Equal(new[] { "cancelado", "confirmado" }, lista!.Select(n => n.Tipo));
        eventos.Remover(inscricao.Id);
        eventos.Remover(privada.Id);
    }

    [Fact]
    public async Task Parceiro_AlteraAgendamento_NotificaAmbosEIsolaOutrasContas()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        var emailCliente = $"{Guid.NewGuid():N}@teste.com";
        using var cliente = await factory.ClienteAsync(email: emailCliente);
        using var outroCliente = await factory.ClienteAsync();
        var servico = await barbeiro.CriarServicoAsync(30);
        var agendado = await (await cliente.AgendarAsync(servico, "2027-03-20T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.NotNull(agendado);
        var confirmacao = Assert.Single((await cliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!);
        Assert.Empty((await outroCliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await outroCliente.PostAsync($"/api/notificacoes/{confirmacao.Id}/lida", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/agenda/agendamentos/{agendado.Id}/cancelar", null)).StatusCode);

        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var outroEmail = $"{Guid.NewGuid():N}@teste.com";
        db.Barbeiros.Add(new Barbeiro { Nome = "Outro", Email = outroEmail });
        await db.SaveChangesAsync();
        using var outroBarbeiro = factory.CreateClient();
        var codigo = await factory.SolicitarCodigoAsync(outroBarbeiro, outroEmail, "barbeiro/login");
        var login = await outroBarbeiro.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(outroEmail, codigo));
        outroBarbeiro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await outroBarbeiro.PostAsync($"/api/agenda/agendamentos/{agendado.Id}/cancelar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outroBarbeiro.PostAsJsonAsync($"/api/agenda/agendamentos/{agendado.Id}/remarcar", new RemarcarParceiroRequest(DateTime.Parse("2027-03-20T14:00:00")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await barbeiro.PostAsJsonAsync($"/api/agenda/agendamentos/{agendado.Id}/remarcar", new { })).StatusCode);
        var ocupado = await cliente.AgendarAsync(servico, "2027-03-20T15:00:00");
        Assert.Equal(HttpStatusCode.Created, ocupado.StatusCode);
        var conflito = await barbeiro.PostAsJsonAsync($"/api/agenda/agendamentos/{agendado.Id}/remarcar", new RemarcarParceiroRequest(DateTime.Parse("2027-03-20T15:00:00")));
        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);
        var aposConflito = (await cliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!;
        Assert.DoesNotContain(aposConflito, n => n.Tipo == "remarcado");

        var remarcacao = await barbeiro.PostAsJsonAsync($"/api/agenda/agendamentos/{agendado.Id}/remarcar", new RemarcarParceiroRequest(DateTime.Parse("2027-03-20T14:00:00")));
        Assert.Equal(HttpStatusCode.OK, remarcacao.StatusCode);
        var novo = await remarcacao.Content.ReadFromJsonAsync<AgendamentoResponse>();
        Assert.Equal(HttpStatusCode.OK, (await barbeiro.PostAsync($"/api/agenda/agendamentos/{novo!.Id}/cancelar", null)).StatusCode);
        var listaCliente = (await cliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!;
        var listaParceiro = (await barbeiro.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!;
        Assert.Equal(new[] { "cancelado", "remarcado", "confirmado", "confirmado" }, listaCliente.Select(n => n.Tipo));
        Assert.Equal(listaCliente.Select(n => n.Tipo), listaParceiro.Select(n => n.Tipo));
        Assert.NotNull(listaCliente[1].DataHoraAnterior);
        Assert.Empty((await outroCliente.GetFromJsonAsync<List<NotificacaoParceiroResponse>>("/api/notificacoes"))!);
        await escopo.ServiceProvider.GetRequiredService<LembreteAgendamentoService>().EnviarPendentesAsync();
        foreach (var email in new[] { emailCliente, BarbeariaWebApplicationFactory.EmailBarbeiro })
        {
            Assert.Contains(factory.Lembretes, e => e.Email == email && e.Titulo == "Agendamento remarcado");
            Assert.Contains(factory.Lembretes, e => e.Email == email && e.Titulo == "Agendamento cancelado");
        }
    }

    [Fact]
    public async Task FluxoCliente_RecebeAlteracaoDoParceiro()
    {
        using var factory = new BarbeariaWebApplicationFactory();
        using var barbeiro = await factory.BarbeiroAsync();
        using var cliente = await factory.ClienteAsync();
        var servico = await barbeiro.CriarServicoAsync();
        var agendado = await (await cliente.AgendarAsync(servico, "2027-03-21T10:00:00")).Content.ReadFromJsonAsync<AgendamentoResponse>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var resposta = await cliente.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/notificacoes/fluxo"), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        resposta.EnsureSuccessStatusCode();
        using var leitor = new StreamReader(await resposta.Content.ReadAsStreamAsync(timeout.Token));
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal("", await leitor.ReadLineAsync(timeout.Token));
        Assert.Equal(HttpStatusCode.OK, (await barbeiro.PostAsync($"/api/agenda/agendamentos/{agendado!.Id}/cancelar", null)).StatusCode);
        Assert.Equal("data: atualizar", await leitor.ReadLineAsync(timeout.Token));
    }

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
        Assert.Equal(7, await worker.EnviarPendentesAsync());
        Assert.Equal(4, email.Enviados.Count(item => item.Email == BarbeariaWebApplicationFactory.EmailBarbeiro));
        Assert.Equal(3, email.Enviados.Count(item => item.Email == endereco));
        Assert.Equal(1, await worker.EnviarPendentesAsync());
        Assert.Equal(0, await worker.EnviarPendentesAsync());
        Assert.Equal(8, email.Enviados.Count);
        Assert.Equal(4, email.Enviados.Count(item => item.Email == endereco));
        Assert.Equal(4, email.Enviados.Count(item => item.Email == BarbeariaWebApplicationFactory.EmailBarbeiro));
        Assert.Equal(4, email.Enviados.Count(e => e.Titulo == "Agendamento confirmado"));
        var cancelamento = Assert.Single(email.Enviados, e => e.Titulo == "Agendamento cancelado" && e.Email == endereco);
        Assert.Equal("01/02/2027 às 10:00", cancelamento.DataHora);
        var remarcacao = Assert.Single(email.Enviados, e => e.Titulo == "Agendamento remarcado" && e.Email == endereco);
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
        Assert.False(await db.NotificacoesAgendamento.AnyAsync(n => n.Tipo == "remarcado"));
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
