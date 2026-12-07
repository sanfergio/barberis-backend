using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class BarbeariaWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string EmailBarbeiro = "barbeiro@teste.local";
    public const int BarbeariaSeedId = 1;
    public const int ProfissionalSeedId = 1;

    private readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"barbershop-{Guid.NewGuid():N}.db");

    public ConcurrentDictionary<string, string> Codigos { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_arquivo}");
        builder.UseSetting("Jwt:Chave", "chave-de-teste-com-mais-de-32-caracteres");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(new EmailFalsoService(Codigos));
        });
    }

    public async Task GarantirBarbeariaAsync()
    {
        using var escopo = Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Barbearias.AnyAsync())
        {
            return;
        }

        var barbeiro = new Barbeiro { Nome = "Barbeiro", Email = EmailBarbeiro };
        db.Barbeiros.Add(barbeiro);
        await db.SaveChangesAsync();

        db.Barbearias.Add(new Barbearia
        {
            Id = BarbeariaSeedId,
            Nome = "Barbearia Central",
            Nickname = "barbeariacentral",
            Descricao = "Barbearia de teste",
            Endereco = "Rua de Teste, 1",
            Latitude = -22.9069,
            Longitude = -43.1094,
            BarbeiroId = barbeiro.Id
        });
        await db.SaveChangesAsync();

        db.Profissionais.Add(new Profissional { Id = ProfissionalSeedId, BarbeariaId = BarbeariaSeedId, Nome = "Carlos" });
        await db.SaveChangesAsync();
    }

    public async Task<string> SolicitarCodigoAsync(HttpClient client, string email, string rota)
    {
        var resposta = await client.PostAsJsonAsync($"/api/auth/{rota}/codigo", new SolicitarCodigoRequest(email));
        resposta.EnsureSuccessStatusCode();
        return Codigos[email];
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (File.Exists(_arquivo))
        {
            File.Delete(_arquivo);
        }
    }
}

public class EmailFalsoService(ConcurrentDictionary<string, string> codigos) : IEmailService
{
    public Task EnviarCodigoAsync(string email, string codigo)
    {
        codigos[email] = codigo;
        return Task.CompletedTask;
    }
}

public static class ClienteApiExtensions
{
    public static async Task<HttpClient> BarbeiroAsync(this BarbeariaWebApplicationFactory factory)
    {
        await factory.GarantirBarbeariaAsync();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var codigo = await factory.SolicitarCodigoAsync(client, BarbeariaWebApplicationFactory.EmailBarbeiro, "barbeiro/login");
        var resposta = await client.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(BarbeariaWebApplicationFactory.EmailBarbeiro, codigo));
        resposta.EnsureSuccessStatusCode();
        return ComToken(client, (await resposta.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
    }

    public static async Task<HttpClient> ClienteAsync(this BarbeariaWebApplicationFactory factory, string telefone = "(11) 99999-0000")
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(client, email, "cliente/cadastro");
        var resposta = await client.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", email, telefone, codigo));
        resposta.EnsureSuccessStatusCode();
        return ComToken(client, (await resposta.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
    }

    public static async Task<int> CriarServicoAsync(this HttpClient client, int duracaoMinutos = 60)
    {
        var resposta = await client.PostAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos", new ServicoRequest("Corte", 40, duracaoMinutos));
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<ServicoResponse>())!.Id;
    }

    public static Task<HttpResponseMessage> AgendarAsync(this HttpClient client, int servicoId, string dataHora, string telefone = "(11) 99999-0000") =>
        client.AgendarAsync([servicoId], dataHora, telefone);

    public static Task<HttpResponseMessage> AgendarAsync(this HttpClient client, List<int> servicoIds, string dataHora, string telefone = "(11) 99999-0000") =>
        client.PostAsJsonAsync("/api/agendamentos", new AgendamentoRequest("Cliente", telefone, BarbeariaWebApplicationFactory.ProfissionalSeedId, servicoIds, DateTime.Parse(dataHora)));

    private static HttpClient ComToken(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

