using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AgendaBarbeiroService(IProfissionalRepository profissionais, IAgendaRepository agendas, AgendaService agenda)
{
    public async Task<List<LembreteParceiroResponse>> ListarLembretesAsync(int donoId, CancellationToken cancellationToken)
    {
        var agora = DateTimeOffset.UtcNow;
        var agendamentos = await agendas.ListarConfirmadosDoDonoAsync(donoId, cancellationToken);
        return agendamentos
            .Where(a => a.DataHoraInicio > agora && a.DataHoraInicio <= agora.AddHours(24))
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => new LembreteParceiroResponse(
                a.Id, a.Profissional.Barbearia.Nome, a.ClienteNome, a.Profissional.Nome,
                a.Itens.Select(i => i.Nome).ToList(),
                TimeZoneInfo.ConvertTime(a.DataHoraInicio, agenda.Fuso),
                a.LembreteEnviadoEmUtc != null))
            .ToList();
    }

    public async Task<List<AgendamentoResponse>> ListarDoDiaAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);

        var (inicio, fim) = agenda.IntervaloDoDia(data);
        var agendamentos = await agendas.ListarConfirmadosDoProfissionalAsync(profissionalId);

        return agendamentos
            .Where(a => a.DataHoraInicio >= inicio && a.DataHoraInicio < fim)
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => AgendamentoResponse.De(a, agenda.Fuso))
            .ToList();
    }

    public async Task<List<AgendamentoResponse>> ListarDaSemanaAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);

        var inicioSemana = data.AddDays(-(((int)data.DayOfWeek + 6) % 7));
        var (inicio, _) = agenda.IntervaloDoDia(inicioSemana);
        var (_, fim) = agenda.IntervaloDoDia(inicioSemana.AddDays(7));
        var agendamentos = await agendas.ListarConfirmadosDoProfissionalAsync(profissionalId);

        return agendamentos
            .Where(a => a.DataHoraInicio >= inicio && a.DataHoraInicio < fim)
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => AgendamentoResponse.De(a, agenda.Fuso))
            .ToList();
    }

    public async Task<List<BloqueioResponse>> ListarBloqueiosAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);

        var (inicio, fim) = agenda.IntervaloDoDia(data);
        var bloqueios = await agendas.ListarBloqueiosDoProfissionalAsync(profissionalId);

        return bloqueios
            .Where(b => b.DataHoraInicio < fim && b.DataHoraFim > inicio)
            .OrderBy(b => b.DataHoraInicio)
            .Select(b => BloqueioResponse.De(b, agenda.Fuso))
            .ToList();
    }

    public async Task<List<BloqueioResponse>> ListarBloqueiosDaSemanaAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);

        var inicioSemana = data.AddDays(-(((int)data.DayOfWeek + 6) % 7));
        var (inicio, _) = agenda.IntervaloDoDia(inicioSemana);
        var (_, fim) = agenda.IntervaloDoDia(inicioSemana.AddDays(7));
        var bloqueios = await agendas.ListarBloqueiosDoProfissionalAsync(profissionalId);

        return bloqueios
            .Where(b => b.DataHoraInicio < fim && b.DataHoraFim > inicio)
            .OrderBy(b => b.DataHoraInicio)
            .Select(b => BloqueioResponse.De(b, agenda.Fuso))
            .ToList();
    }

    public async Task<BloqueioResponse> CriarBloqueioAsync(BloqueioRequest request, int donoId)
    {
        await VerificarDonoAsync(request.ProfissionalId, donoId);

        var inicio = agenda.ParaUtc(request.DataHoraInicio);
        var fim = agenda.ParaUtc(request.DataHoraFim);
        if (fim <= inicio)
        {
            throw new ValidacaoException("O fim deve ser posterior ao início.");
        }

        var bloqueio = await agendas.ExecutarSerializavelAsync(async () =>
        {
            if (await agenda.HorarioOcupadoAsync(request.ProfissionalId, inicio, fim))
            {
                throw new ConflitoException("Já existe agendamento ou bloqueio nesse período.");
            }

            var novo = new BloqueioHorario
            {
                ProfissionalId = request.ProfissionalId,
                DataHoraInicio = inicio,
                DataHoraFim = fim,
                Motivo = request.Motivo ?? string.Empty
            };
            await agendas.AdicionarBloqueioAsync(novo);
            return novo;
        });

        return BloqueioResponse.De(bloqueio, agenda.Fuso);
    }

    public async Task RemoverBloqueioAsync(int id, int donoId)
    {
        var bloqueio = await agendas.BuscarBloqueioAsync(id)
            ?? throw new NaoEncontradoException("Bloqueio não encontrado.");
        if (await profissionais.BuscarDoDonoAsync(bloqueio.ProfissionalId, donoId) is null)
        {
            throw new NaoEncontradoException("Bloqueio não encontrado.");
        }

        await agendas.RemoverBloqueioAsync(bloqueio);
    }

    private async Task VerificarDonoAsync(int profissionalId, int donoId)
    {
        if (await profissionais.BuscarDoDonoAsync(profissionalId, donoId) is null)
        {
            throw new NaoEncontradoException("Barbeiro não encontrado.");
        }
    }
}
