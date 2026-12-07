using Barbershop.Api.Data;
using Barbershop.Api.Dtos;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Barbershop.Api.Tests;

public class AuthTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task Login_CodigoInvalido_Retorna401()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var codigo = await factory.SolicitarCodigoAsync(anonimo, BarbeariaWebApplicationFactory.EmailBarbeiro, "barbeiro/login");
        var codigoErrado = ((int.Parse(codigo) + 1) % 10000).ToString("D4");

        var resposta = await anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(BarbeariaWebApplicationFactory.EmailBarbeiro, codigoErrado));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Login_CodigoSimultaneo_AutorizaApenasUmaRequisicao()
    {
        await factory.GarantirBarbeariaAsync();
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = BarbeariaWebApplicationFactory.EmailBarbeiro;
        var codigo = await factory.SolicitarCodigoAsync(anonimo, email, "barbeiro/login");

        var respostas = await Task.WhenAll(
            anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(email, codigo)),
            anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(email, codigo)));

        Assert.Single(respostas, resposta => resposta.IsSuccessStatusCode);
        Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cadastro_CodigoInvalido_Retorna401()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/cadastro");
        var codigoErrado = ((int.Parse(codigo) + 1) % 10000).ToString("D4");

        var resposta = await anonimo.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", email, "(11) 98888-0000", codigoErrado));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Login_AposCincoCodigosInvalidos_InvalidaCodigo()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var codigo = await factory.SolicitarCodigoAsync(anonimo, BarbeariaWebApplicationFactory.EmailBarbeiro, "barbeiro/login");
        var codigoErrado = ((int.Parse(codigo) + 1) % 10000).ToString("D4");

        for (var tentativa = 0; tentativa < 5; tentativa++)
        {
            var resposta = await anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(BarbeariaWebApplicationFactory.EmailBarbeiro, codigoErrado));
            Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        }

        var codigoCorreto = await anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(BarbeariaWebApplicationFactory.EmailBarbeiro, codigo));

        Assert.Equal(HttpStatusCode.Unauthorized, codigoCorreto.StatusCode);
    }

    [Fact]
    public async Task LoginBarbeiro_ComEmailDeCliente_Retorna404()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigoCadastro = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/cadastro");
        await anonimo.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", email, "(11) 98888-0000", codigoCadastro, "1.0"));
        var codigoLogin = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/login");

        var resposta = await anonimo.PostAsJsonAsync("/api/auth/barbeiro/login", new LoginRequest(email, codigoLogin));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task SolicitarCodigoLogin_ContaInexistente_Retorna404SemEnviarEmail()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";

        var resposta = await anonimo.PostAsJsonAsync("/api/auth/cliente/login/codigo", new SolicitarCodigoRequest(email));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.False(factory.Codigos.ContainsKey(email));
    }

    [Fact]
    public async Task SolicitarCodigoCadastro_EmailJaCadastrado_Retorna409()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/cadastro");
        await anonimo.PostAsJsonAsync("/api/auth/cliente/cadastro", new CadastroRequest("Cliente", email, "(11) 98888-0000", codigo, "1.0"));

        var resposta = await anonimo.PostAsJsonAsync("/api/auth/cliente/cadastro/codigo", new SolicitarCodigoRequest(email));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task CadastroCliente_SemAceiteDosTermos_Retorna400()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/cadastro");

        var resposta = await anonimo.PostAsJsonAsync(
            "/api/auth/cliente/cadastro",
            new CadastroRequest("Cliente", email, "(11) 98888-0000", codigo));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CadastroCliente_ComAceiteDosTermos_RegistraVersaoEData()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(anonimo, email, "cliente/cadastro");
        var antes = DateTimeOffset.UtcNow;

        var resposta = await anonimo.PostAsJsonAsync(
            "/api/auth/cliente/cadastro",
            new CadastroRequest("Cliente", email, "(11) 98888-0000", codigo, "1.0"));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var cliente = await db.Clientes.SingleAsync(c => c.Email == email);
        Assert.Equal("1.0", cliente.VersaoTermosAceitos);
        Assert.InRange(cliente.TermosAceitosEmUtc!.Value, antes, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task SubstituirCodigo_DuasVezes_MantemApenasCodigoMaisRecente()
    {
        var email = $"{Guid.NewGuid():N}@teste.com";
        using var escopo = factory.Services.CreateScope();
        var codigos = escopo.ServiceProvider.GetRequiredService<ICodigoAutenticacaoRepository>();

        await codigos.SubstituirAsync(new CodigoAutenticacao
        {
            Papel = "cliente",
            Email = email,
            Codigo = "1111",
            ExpiraEmUtc = DateTime.UtcNow.AddMinutes(10)
        });
        await codigos.SubstituirAsync(new CodigoAutenticacao
        {
            Papel = "cliente",
            Email = email,
            Codigo = "2222",
            ExpiraEmUtc = DateTime.UtcNow.AddMinutes(10)
        });

        using var consulta = factory.Services.CreateScope();
        var db = consulta.ServiceProvider.GetRequiredService<AppDbContext>();
        var existentes = await db.CodigosAutenticacao
            .Where(c => c.Papel == "cliente" && c.Email == email)
            .ToListAsync();

        var codigo = Assert.Single(existentes);
        Assert.Equal("2222", codigo.Codigo);
    }

    [Fact]
    public async Task HorariosDisponiveis_SemToken_Retorna200()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());
        var servicoId = await _barbeiro.CriarServicoAsync();

        var resposta = await anonimo.GetAsync($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-05&servicoIds={servicoId}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Agenda_SemToken_Retorna401()
    {
        var anonimo = factory.CreateClient(new WebApplicationFactoryClientOptions());

        var resposta = await anonimo.GetAsync("/api/agenda?profissionalId=1&data=2027-01-05");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Agenda_ComTokenDeCliente_Retorna403()
    {
        var resposta = await _cliente.GetAsync("/api/agenda?profissionalId=1&data=2027-01-05");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Agenda_ComTokenDeBarbeiro_Retorna200()
    {
        var resposta = await _barbeiro.GetAsync("/api/agenda?profissionalId=1&data=2027-01-05");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarServico_ComTokenDeCliente_Retorna403()
    {
        var resposta = await _cliente.PostAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos", new ServicoRequest("Corte", 40, 60));

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarAgendamento_ComTokenDeBarbeiro_Retorna403()
    {
        var servicoId = await _barbeiro.CriarServicoAsync();

        var resposta = await _barbeiro.AgendarAsync(servicoId, "2027-01-17T10:00:00");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }
}
