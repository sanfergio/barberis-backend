using Barbershop.Api.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class BarbeariaWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string EmailBarbeiro = "barbeiro@teste.local";
    public const string SenhaBarbeiro = "senha-barbeiro-123";
    public const int BarbeariaSeedId = 1;
    public const int ProfissionalSeedId = 1;

    private readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"barbershop-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_arquivo}");
        builder.UseSetting("Jwt:Chave", "chave-de-teste-com-mais-de-32-caracteres");
        builder.UseSetting("Barbeiro:Email", EmailBarbeiro);
        builder.UseSetting("Barbeiro:Senha", SenhaBarbeiro);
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

public static class ClienteApiExtensions
{
    public static async Task<HttpClient> BarbeiroAsync(this BarbeariaWebApplicationFactory factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var resposta = await client.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(BarbeariaWebApplicationFactory.EmailBarbeiro, BarbeariaWebApplicationFactory.SenhaBarbeiro));
        resposta.EnsureSuccessStatusCode();
        return ComToken(client, (await resposta.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
    }

    public static async Task<HttpClient> ClienteAsync(this BarbeariaWebApplicationFactory factory, string telefone = "(11) 99999-0000")
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var resposta = await client.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", $"{Guid.NewGuid():N}@teste.com", telefone, "senha-cliente-123"));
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

