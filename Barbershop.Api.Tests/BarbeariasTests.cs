using Barbershop.Api.Dtos;
using Barbershop.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Barbershop.Api.Tests;

public class BarbeariasTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    private readonly HttpClient _barbeiro = factory.BarbeiroAsync().GetAwaiter().GetResult();
    private readonly HttpClient _cliente = factory.ClienteAsync().GetAwaiter().GetResult();

    [Fact]
    public async Task Buscar_FiltraPeloRaioEmKm()
    {
        var distante = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Barbearia Distante", "distante", "Rua longe", -22.95, -43.2, "01001000", "1"));
        var distanteId = (await distante.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;

        var resposta = await _cliente.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias?latitude=-22.9069&longitude=-43.1094&raioKm=5");

        Assert.Contains(resposta!, b => b.Id == BarbeariaWebApplicationFactory.BarbeariaSeedId);
        Assert.DoesNotContain(resposta!, b => b.Id == distanteId);
    }

    [Fact]
    public async Task Buscar_RaioZeroOuNegativo_Retorna400()
    {
        var resposta = await _cliente.GetAsync("/api/barbearias?latitude=-22.9&longitude=-43.1&raioKm=0");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task CriarBarbearia_NicknameDuplicado_Retorna409()
    {
        var resposta = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Outra", "@barbeariacentral", "Rua outra", -22.9, -43.1));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task DetalharPorNickname_AceitaArrobaEMaiusculas()
    {
        var resposta = await _cliente.GetFromJsonAsync<BarbeariaDetalheResponse>("/api/barbearias/apelido/@BarbeariaCentral");

        Assert.Equal(BarbeariaWebApplicationFactory.BarbeariaSeedId, resposta!.Id);
        Assert.Equal("barbeariacentral", resposta.Nickname);
    }

    [Fact]
    public async Task AtualizarPerfil_HorarioDeFuncionamentoRestringeAgenda()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var perfil = new BarbeariaPerfilRequest("barbeariacentral", "Descrição", "Rua de Teste, 1", "10:00", "12:00");

        var atualizacao = await _barbeiro.PutAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}", perfil);
        var horarios = await _cliente.GetFromJsonAsync<List<DateTimeOffset>>($"/api/horarios-disponiveis?profissionalId={BarbeariaWebApplicationFactory.ProfissionalSeedId}&data=2027-01-12&servicoIds={servicoId}");

        Assert.Equal(HttpStatusCode.NoContent, atualizacao.StatusCode);
        Assert.Equal(10, horarios!.First().Hour);
        Assert.Equal(11, horarios!.Last().Hour);
        Assert.Equal(30, horarios!.Last().Minute);
    }

    [Fact]
    public async Task CriarPacote_ComposicaoAparecenaListaDeServicos()
    {
        var servicoId = await _barbeiro.CriarServicoAsync(30);

        var criacao = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos", new ServicoRequest("Combo teste", 60, 60, true, true, [servicoId]));
        var lista = await _cliente.GetFromJsonAsync<List<ServicoResponse>>($"/api/barbearias/{BarbeariaWebApplicationFactory.BarbeariaSeedId}/servicos");

        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        Assert.Contains(lista!, s => s.Nome == "Combo teste" && s.EhPacote && s.ServicoIds.Contains(servicoId));
    }

    [Fact]
    public async Task AtualizarPerfil_AlteraNomeEPreservaNomeQuandoOmitido()
    {
        var criada = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Nome anterior", "testeperfil", "Rua antiga", -22.9, -43.1, "01001000", "1"));
        var id = (await criada.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;
        var perfil = new BarbeariaPerfilRequest("testeperfil", "Descrição", "Rua nova, 10", "09:00", "19:00", " Novo nome ", "01001000", "10");
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil with { Nome = null, Endereco = "Praça da Sé, 10 - Sé, São Paulo/SP - CEP 01001-000", Cep = null, Numero = null })).StatusCode);

        var detalhe = await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}");
        Assert.Equal("Novo nome", detalhe!.Nome);
        Assert.Equal("Praça da Sé, 10 - Sé, São Paulo/SP - CEP 01001-000", detalhe.Endereco);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil with { Nome = " " })).StatusCode);
    }

    [Fact]
    public async Task Profissional_EditaERemoveApenasNaBarbeariaCorreta()
    {
        var id = BarbeariaWebApplicationFactory.BarbeariaSeedId;
        var criado = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/profissionais", new ProfissionalRequest("Nome antigo"));
        var profissional = (await criado.Content.ReadFromJsonAsync<ProfissionalResponse>())!;
        var caminho = $"/api/barbearias/{id}/profissionais/{profissional.Id}";
        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.DeleteAsync(caminho)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/999999/profissionais/{profissional.Id}", new ProfissionalRequest("Outro"))).StatusCode);
        var outro = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(outro, email, "barbeiro/cadastro");
        var cadastro = await outro.PostAsJsonAsync("/api/auth/barbeiro/cadastro", new CadastroRequest("Outro", email, "(11) 99999-1111", codigo));
        outro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await cadastro.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await outro.DeleteAsync(caminho)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _barbeiro.PutAsJsonAsync(caminho, new ProfissionalRequest(" Nome novo "))).StatusCode);
        var detalhe = await _cliente.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/{id}");
        Assert.Contains(detalhe!.Barbeiros, p => p.Id == profissional.Id && p.Nome == "Nome novo");
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync(caminho)).StatusCode);
        detalhe = await _cliente.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/{id}");
        Assert.DoesNotContain(detalhe!.Barbeiros, p => p.Id == profissional.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await _barbeiro.DeleteAsync(caminho)).StatusCode);
    }

    [Fact]
    public async Task RemoverProfissional_ComAgendamentoFuturo_RetornaConflito()
    {
        var id = BarbeariaWebApplicationFactory.BarbeariaSeedId;
        var criado = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/profissionais", new ProfissionalRequest("Com agenda"));
        var profissional = (await criado.Content.ReadFromJsonAsync<ProfissionalResponse>())!;
        var servicoId = await _barbeiro.CriarServicoAsync(30);
        var agendamento = await _cliente.PostAsJsonAsync("/api/agendamentos", new AgendamentoRequest("Cliente", "(11) 99999-0000", profissional.Id, [servicoId], DateTime.Today.AddDays(30).AddHours(10)));
        Assert.Equal(HttpStatusCode.Created, agendamento.StatusCode);
        var agendamentoId = (await agendamento.Content.ReadFromJsonAsync<AgendamentoResponse>())!.Id;

        var resposta = await _barbeiro.DeleteAsync($"/api/barbearias/{id}/profissionais/{profissional.Id}");
        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        var detalhe = await _cliente.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/{id}");
        Assert.Contains(detalhe!.Barbeiros, p => p.Id == profissional.Id);
        Assert.Equal(HttpStatusCode.OK, (await _cliente.PostAsJsonAsync($"/api/agendamentos/{agendamentoId}/cancelar", new CancelarAgendamentoRequest("(11) 99999-0000"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"/api/barbearias/{id}/profissionais/{profissional.Id}")).StatusCode);
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Agendamentos.AnyAsync(a => a.Id == agendamentoId && a.ProfissionalId == profissional.Id));
    }

    [Fact]
    public async Task Swagger_DocumentaEndpointsDeProfissionais()
    {
        using var documento = JsonDocument.Parse(await _cliente.GetStringAsync("/swagger/v1/swagger.json"));
        var caminho = documento.RootElement.GetProperty("paths").GetProperty("/api/barbearias/{id}/profissionais/{profissionalId}");
        Assert.True(caminho.TryGetProperty("put", out _));
        Assert.True(caminho.TryGetProperty("delete", out _));
    }

    [Fact]
    public async Task Anuncio_ExigeTodosOsItensEDeixaDeSerPublicadoAoDesativarServico()
    {
        var criada = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Nova", "anuncionovo", "não confiável", -22.9, -43.1, "01001000", "10"));
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var id = (await criada.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;
        var url = $"/api/barbearias/minhas/{id}";
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/api/barbearias/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync("/api/barbearias/apelido/anuncionovo")).StatusCode);
        Assert.DoesNotContain((await _cliente.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias"))!, b => b.Id == id);

        var adicionado = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/profissionais", new ProfissionalRequest("Profissional"));
        var profissional = (await adicionado.Content.ReadFromJsonAsync<ProfissionalResponse>())!;
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        var resposta = await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/servicos", new ServicoRequest("Corte", 40, 30));
        var servico = (await resposta.Content.ReadFromJsonAsync<ServicoResponse>())!;
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/imagens", new ImagemRequest("https://example.com/foto.jpg", 0));
        Assert.True((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        Assert.Equal(HttpStatusCode.OK, (await _cliente.GetAsync($"/api/barbearias/{id}")).StatusCode);
        Assert.Contains((await _cliente.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias"))!, b => b.Id == id);

        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"/api/barbearias/{id}/profissionais/{profissional.Id}")).StatusCode);
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/profissionais", new ProfissionalRequest("Outro"));
        Assert.True((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        using (var escopo = factory.Services.CreateScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            var barbearia = await db.Barbearias.FindAsync(id);
            barbearia!.EnderecoValidado = false;
            await db.SaveChangesAsync();
        }
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        var perfil = new BarbeariaPerfilRequest("anuncionovo", "Descrição", "Rua antiga", "09:00", "19:00", "Nova", "01001000", "10");
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil)).StatusCode);
        Assert.True((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        Assert.Equal(HttpStatusCode.OK, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}/servicos/{servico.Id}", new ServicoRequest("Corte", 40, 30, false))).StatusCode);
        Assert.False((await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>(url))!.AdsStatus);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"/api/barbearias/{id}")).StatusCode);
    }

    [Fact]
    public async Task EnderecoInvalido_NaoCriaNemAlteraBarbearia()
    {
        var invalida = new BarbeariaRequest("Nova", "enderecoinvalido", "Rua inventada", 0, 0, "99999999", "10");
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsJsonAsync("/api/barbearias", invalida)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsJsonAsync("/api/barbearias", invalida with { Cep = "01001000", Numero = "" })).StatusCode);
        var valida = await _barbeiro.PostAsJsonAsync("/api/barbearias", invalida with { Cep = "01001000" });
        var id = (await valida.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;
        var antes = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}"))!;
        var perfil = new BarbeariaPerfilRequest("enderecoinvalido", "Descrição", "Rua falsa", "09:00", "19:00", "Nova", "99999999", "1");
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil)).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{id}", perfil with { Cep = "22222222" })).StatusCode);
        var depois = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}"))!;
        Assert.Equal(antes.Endereco, depois.Endereco);
    }

    [Fact]
    public async Task Coordenadas_SaoObtidasDoCepNaCriacaoEAlteracao()
    {
        var criada = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Nova", "coordenadas", "Não confiável", 1, 2, "01001000", "10"));
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var barbearia = (await criada.Content.ReadFromJsonAsync<BarbeariaResponse>())!;
        Assert.Equal(-23.5475, barbearia.Latitude);
        Assert.Equal(-46.63611, barbearia.Longitude);

        var perfil = new BarbeariaPerfilRequest("coordenadas", "Descrição", "Novo endereço", "09:00", "19:00", "Nova", "33333333", "10");
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{barbearia.Id}", perfil)).StatusCode);
        var detalhe = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{barbearia.Id}"))!;
        Assert.Equal(-22.9069, detalhe.Latitude);
        Assert.Equal(-43.1729, detalhe.Longitude);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await _barbeiro.PutAsJsonAsync($"/api/barbearias/{barbearia.Id}", perfil with { Cep = "11111111" })).StatusCode);
        var depois = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{barbearia.Id}"))!;
        Assert.Equal(detalhe.Endereco, depois.Endereco);
        Assert.Equal(detalhe.Latitude, depois.Latitude);
        Assert.Equal(detalhe.Longitude, depois.Longitude);
    }

    [Fact]
    public async Task Fotos_UploadPerfilLimiteAutorizacaoERemocao()
    {
        var criada = await _barbeiro.PostAsJsonAsync("/api/barbearias", new BarbeariaRequest("Fotos", $"fotos{Guid.NewGuid():N}"[..20], "Rua", 0, 0, "01001000", "1"));
        var id = (await criada.Content.ReadFromJsonAsync<BarbeariaResponse>())!.Id;
        var caminho = $"/api/barbearias/{id}/imagens";
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4//8/AAX+Av4N70a4AAAAAElFTkSuQmCC");
        static MultipartFormDataContent Arquivo(byte[] dados, string tipo)
        {
            var corpo = new MultipartFormDataContent();
            var arquivo = new ByteArrayContent(dados);
            arquivo.Headers.ContentType = new MediaTypeHeaderValue(tipo);
            corpo.Add(arquivo, "arquivo", "foto.png");
            return corpo;
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.PostAsync($"{caminho}/upload", Arquivo(png, "image/png"))).StatusCode);
        var outro = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@teste.com";
        var codigo = await factory.SolicitarCodigoAsync(outro, email, "barbeiro/cadastro");
        var cadastro = await outro.PostAsJsonAsync("/api/auth/barbeiro/cadastro", new CadastroRequest("Outro", email, "(11) 99999-1111", codigo));
        outro.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await cadastro.Content.ReadFromJsonAsync<SessaoResponse>())!.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await outro.PostAsync($"{caminho}/upload", Arquivo(png, "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo([137, 80, 78, 71, 13, 10, 26, 10], "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(png, "image/jpeg"))).StatusCode);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(png, "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(png, "image/png"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsJsonAsync(caminho, new ImagemRequest("https://example.com/extra.jpg", 0))).StatusCode);

        var detalhe = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}"))!;
        Assert.Equal(5, detalhe.Fotos.Count);
        var escolhida = detalhe.Fotos[3];
        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.PutAsync($"{caminho}/{escolhida.Id}/principal", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PutAsync($"{caminho}/{escolhida.Id}/principal", null)).StatusCode);
        detalhe = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}"))!;
        Assert.Equal(escolhida.Id, detalhe.Fotos[0].Id);
        Assert.True(detalhe.Fotos[0].Principal);
        Assert.Equal(escolhida.Url, detalhe.Imagens[0]);
        Assert.Equal(HttpStatusCode.Created, (await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/profissionais", new ProfissionalRequest("Barbeiro"))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _barbeiro.PostAsJsonAsync($"/api/barbearias/{id}/servicos", new ServicoRequest("Corte", 40, 30))).StatusCode);
        var anuncios = (await _cliente.GetFromJsonAsync<List<BarbeariaResumoResponse>>("/api/barbearias"))!;
        Assert.Equal(escolhida.Url, anuncios.Single(b => b.Id == id).FotoPerfil);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"{caminho}/{escolhida.Id}")).StatusCode);
        detalhe = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{id}"))!;
        Assert.Equal(4, detalhe.Fotos.Count);
        Assert.True(detalhe.Fotos[0].Principal);
        var jpeg = Convert.FromBase64String("/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAABAAEDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAf/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/8QAFAEBAAAAAAAAAAAAAAAAAAAAAP/EABQRAQAAAAAAAAAAAAAAAAAAAAD/2gAMAwEAAhEDEQA/AL+AD//Z");
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(jpeg, "image/jpeg"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.DeleteAsync($"{caminho}/{detalhe.Fotos[0].Id}")).StatusCode);
        var webp = Convert.FromBase64String("UklGRiQAAABXRUJQVlA4IBgAAAAwAQCdASoBAAEAAUAmJaQAA3AA/vz0AAA=");
        Assert.Equal(HttpStatusCode.BadRequest, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(webp, "image/jpeg"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _barbeiro.PostAsync($"{caminho}/upload", Arquivo(webp, "image/webp"))).StatusCode);
    }

    [Fact]
    public async Task Fotos_LegadasContinuamDisponiveis()
    {
        var detalhe = (await _barbeiro.GetFromJsonAsync<BarbeariaDetalheResponse>($"/api/barbearias/minhas/{BarbeariaWebApplicationFactory.BarbeariaSeedId}"))!;
        Assert.Contains(detalhe.Fotos, foto => foto.Url == "https://example.com/foto.jpg");
    }
}
