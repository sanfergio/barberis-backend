using Barbershop.Api.Data;
using Barbershop.Api.Models;
using Barbershop.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Barbershop.Api.Dtos;

namespace Barbershop.Api.Tests;

public class LembreteAgendamentoTests(BarbeariaWebApplicationFactory factory) : IClassFixture<BarbeariaWebApplicationFactory>
{
    [Fact]
    public async Task ListarLembretes_ExigeParceiroEListaSomenteSuaBarbearia()
    {
        using var barbeiro = await factory.BarbeiroAsync();
        using var cliente = await factory.ClienteAsync();
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var outroDono = new Barbeiro { Nome = "Outro", Email = $"{Guid.NewGuid():N}@teste.com" };
        db.Barbeiros.Add(outroDono);
        await db.SaveChangesAsync();
        var outraBarbearia = new Barbearia { Nome = "Outra", Nickname = $"outro{Guid.NewGuid():N}", BarbeiroId = outroDono.Id };
        db.Barbearias.Add(outraBarbearia);
        await db.SaveChangesAsync();
        var outroProfissional = new Profissional { Nome = "Outro", BarbeariaId = outraBarbearia.Id };
        db.Profissionais.Add(outroProfissional);
        await db.SaveChangesAsync();
        var inicio = DateTimeOffset.UtcNow.AddHours(2);
        db.Agendamentos.AddRange(
            new Agendamento { ClienteNome = "Visível", ProfissionalId = 1, DataHoraInicio = inicio, DataHoraFim = inicio.AddMinutes(30), CriadoEm = DateTimeOffset.UtcNow },
            new Agendamento { ClienteNome = "Privado", ProfissionalId = outroProfissional.Id, DataHoraInicio = inicio, DataHoraFim = inicio.AddMinutes(30), CriadoEm = DateTimeOffset.UtcNow },
            new Agendamento { ClienteNome = "Futuro", ProfissionalId = 1, DataHoraInicio = inicio.AddDays(2), DataHoraFim = inicio.AddDays(2).AddMinutes(30), CriadoEm = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        var resultado = await barbeiro.GetFromJsonAsync<List<LembreteParceiroResponse>>("/api/agenda/lembretes");
        var novaRota = await barbeiro.GetFromJsonAsync<List<LembreteParceiroResponse>>("/api/notificacoes/lembretes");
        Assert.Contains(resultado!, l => l.Cliente == "Visível" && !l.EmailEnviado);
        Assert.Contains(novaRota!, l => l.Cliente == "Visível" && !l.EmailEnviado);
        Assert.DoesNotContain(resultado!, l => l.Cliente is "Privado" or "Futuro");
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/agenda/lembretes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/notificacoes/lembretes")).StatusCode);
    }

    [Fact]
    public async Task EnviarPendentes_EnviaLembreteUmaVezParaAgendamentoNasProximas24Horas()
    {
        await factory.GarantirBarbeariaAsync();
        var email = $"{Guid.NewGuid():N}@teste.com";
        using var cliente = await factory.ClienteAsync(email: email);
        using var escopo = factory.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        var conta = await db.Clientes.SingleAsync(c => c.Email == email);
        var servico = await db.Servicos.FirstAsync();
        var inicio = DateTimeOffset.UtcNow.AddHours(23);
        db.Agendamentos.Add(new Agendamento
        {
            ClienteId = conta.Id,
            ClienteNome = conta.Nome,
            ClienteTelefone = conta.Telefone!,
            ProfissionalId = BarbeariaWebApplicationFactory.ProfissionalSeedId,
            DataHoraInicio = inicio,
            DataHoraFim = inicio.AddMinutes(servico.DuracaoMinutos),
            Status = StatusAgendamento.Confirmado,
            CriadoEm = DateTimeOffset.UtcNow,
            Itens =
            [
                new AgendamentoItem
                {
                    ServicoId = servico.Id,
                    Nome = servico.Nome,
                    Preco = servico.Preco,
                    DuracaoMinutos = servico.DuracaoMinutos
                }
            ]
        });
        await db.SaveChangesAsync();

        var service = new LembreteAgendamentoService(
            db,
            escopo.ServiceProvider.GetRequiredService<IEmailService>(),
            escopo.ServiceProvider.GetRequiredService<TimeZoneInfo>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<LembreteAgendamentoService>.Instance);

        Assert.Equal(1, await service.EnviarPendentesAsync());
        Assert.Equal(0, await service.EnviarPendentesAsync());
        var lembrete = Assert.Single(factory.Lembretes);
        Assert.Equal(email, lembrete.Email);
        Assert.Equal("Barbearia Central", lembrete.NomeBarbearia);
        Assert.Equal(servico.Nome, lembrete.Servicos);
    }
}
