using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AgendaBarbeiroService(IProfissionalRepository profissionais, IAgendaRepository agendas, AgendaService agenda)
{
    public async Task<List<AgendamentoResponse>> ListarDoDiaAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);
        await agendas.ConcluirVencidosAsync(DateTimeOffset.UtcNow);

        var (inicio, fim) = agenda.IntervaloDoDia(data);
        var agendamentos = await agendas.ListarDoProfissionalAsync(profissionalId);

        return agendamentos
            .Where(a => a.DataHoraInicio >= inicio && a.DataHoraInicio < fim)
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => AgendamentoResponse.De(a, agenda.Fuso))
            .ToList();
    }

    public async Task<List<AgendamentoResponse>> ListarDaSemanaAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);
        await agendas.ConcluirVencidosAsync(DateTimeOffset.UtcNow);

        var inicioSemana = data.AddDays(-(((int)data.DayOfWeek + 6) % 7));
        var (inicio, _) = agenda.IntervaloDoDia(inicioSemana);
        var (fim, _) = agenda.IntervaloDoDia(inicioSemana.AddDays(7));
        var agendamentos = await agendas.ListarDoProfissionalAsync(profissionalId);

        return agendamentos
            .Where(a => a.DataHoraInicio >= inicio && a.DataHoraInicio < fim)
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => AgendamentoResponse.De(a, agenda.Fuso))
            .ToList();
    }

    public async Task<List<DiaAgendaResponse>> ListarDiasDoMesAsync(int profissionalId, DateOnly data, int donoId)
    {
        await VerificarDonoAsync(profissionalId, donoId);
        await agendas.ConcluirVencidosAsync(DateTimeOffset.UtcNow);
        var primeiro = new DateOnly(data.Year, data.Month, 1);
        var (inicio, _) = agenda.IntervaloDoDia(primeiro);
        var (fim, _) = agenda.IntervaloDoDia(primeiro.AddMonths(1));
        var agendamentos = await agendas.ListarDoProfissionalAsync(profissionalId);
        return agendamentos
            .Where(a => a.DataHoraInicio >= inicio && a.DataHoraInicio < fim)
            .GroupBy(a => DateOnly.FromDateTime(agenda.ParaLocal(a.DataHoraInicio).DateTime))
            .Select(g => new DiaAgendaResponse(g.Key.ToString("yyyy-MM-dd"),
                g.Any(a => a.Status == StatusAgendamento.Confirmado || a.Status == StatusAgendamento.Concluido),
                g.Any(a => a.Status == StatusAgendamento.Cancelado),
                g.Any(a => a.Status == StatusAgendamento.Confirmado),
                g.Any(a => a.Status == StatusAgendamento.Concluido)))
            .OrderBy(d => d.Data)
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
        var (fim, _) = agenda.IntervaloDoDia(inicioSemana.AddDays(7));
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
