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
using Microsoft.Extensions.Hosting;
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
    public ConcurrentBag<LembreteEmail> Lembretes { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_arquivo}");
        builder.UseSetting("Jwt:Chave", "chave-de-teste-com-mais-de-32-caracteres");
        builder.ConfigureTestServices(services =>
        {
            var worker = services.SingleOrDefault(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(LembreteAgendamentoWorker));
            if (worker is not null)
                services.Remove(worker);
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(new EmailFalsoService(Codigos, Lembretes));
            services.RemoveAll<IEnderecoService>();
            services.AddSingleton<IEnderecoService>(new EnderecoService(new HttpClient(new ViaCepFalsoHandler()), Microsoft.Extensions.Logging.Abstractions.NullLogger<EnderecoService>.Instance));
            services.RemoveAll<IImagemStorage>();
            services.AddSingleton<IImagemStorage, ImagemStorageFalso>();
        });
    }

    public class ImagemStorageFalso : IImagemStorage
    {
        public ConcurrentDictionary<string, byte[]> Arquivos { get; } = new();
        public async Task EnviarAsync(string chave, Stream arquivo, string tipo)
        {
            using var copia = new MemoryStream();
            await arquivo.CopyToAsync(copia);
            Arquivos[chave] = copia.ToArray();
        }

        public Task RemoverAsync(string chave)
        {
            Arquivos.TryRemove(chave, out _);
            return Task.CompletedTask;
        }

        public string Url(string valor) => ImagemStorage.Chave(valor) is { } chave ? $"https://storage.teste/{chave}" : valor;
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
            EnderecoValidado = true,
            Latitude = -22.9069,
            Longitude = -43.1094,
            BarbeiroId = barbeiro.Id
        });
        await db.SaveChangesAsync();

        db.Profissionais.Add(new Profissional { Id = ProfissionalSeedId, BarbeariaId = BarbeariaSeedId, Nome = "Carlos" });
        db.Servicos.Add(new Servico { BarbeariaId = BarbeariaSeedId, Nome = "Serviço inicial", Preco = 40, DuracaoMinutos = 30 });
        db.ImagensBarbearia.Add(new ImagemBarbearia { BarbeariaId = BarbeariaSeedId, Url = "https://example.com/foto.jpg" });
        await db.SaveChangesAsync();
    }

    public class ViaCepFalsoHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.Host == "brasilapi.com.br")
            {
                var localizacao = request.RequestUri.AbsolutePath.Contains("11111111")
                    ? """{"location":null}"""
                    : request.RequestUri.AbsolutePath.Contains("33333333")
                        ? """{"location":{"coordinates":{"latitude":"-22.9069","longitude":"-43.1729"}}}"""
                        : """{"location":{"coordinates":{"latitude":"-23.5475","longitude":"-46.63611"}}}""";
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(localizacao, System.Text.Encoding.UTF8, "application/json") });
            }
            if (request.RequestUri!.AbsolutePath.Contains("22222222"))
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable));
            var json = request.RequestUri!.AbsolutePath.Contains("01001000") || request.RequestUri.AbsolutePath.Contains("11111111") || request.RequestUri.AbsolutePath.Contains("33333333")
                ? """{"logradouro":"Praça da Sé","bairro":"Sé","localidade":"São Paulo","uf":"SP"}"""
                : """{"erro":true}""";
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") });
        }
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

public class EmailFalsoService(
    ConcurrentDictionary<string, string> codigos,
    ConcurrentBag<LembreteEmail> lembretes) : IEmailService
{
    public Task EnviarCodigoAsync(string email, string codigo)
    {
        codigos[email] = codigo;
        return Task.CompletedTask;
    }

    public Task EnviarLembreteAsync(LembreteEmail lembrete)
    {
        lembretes.Add(lembrete);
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

    public static async Task<HttpClient> ClienteAsync(this BarbeariaWebApplicationFactory factory, string telefone = "(11) 99999-0000", string? email = null)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions());
        email ??= $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(client, email, "cliente/cadastro");
        var resposta = await client.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", email, telefone, codigo, "1.0"));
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

