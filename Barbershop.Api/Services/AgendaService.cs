using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AgendaService(IAgendaRepository agendas, TimeZoneInfo fuso)
{
    private const int PassoMinutos = 30;

    public TimeZoneInfo Fuso => fuso;

    public DateTimeOffset ParaUtc(DateTime horaLocal)
    {
        var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(horaLocal, DateTimeKind.Unspecified), fuso);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    public DateTimeOffset ParaLocal(DateTimeOffset instante) => TimeZoneInfo.ConvertTime(instante, fuso);

    public (DateTimeOffset Inicio, DateTimeOffset Fim) IntervaloDoDia(DateOnly data) =>
        (ParaUtc(data.ToDateTime(TimeOnly.MinValue)), ParaUtc(data.AddDays(1).ToDateTime(TimeOnly.MinValue)));

    public bool EhInicioValido(DateTimeOffset inicio)
    {
        var local = ParaLocal(inicio);
        return local.Minute % PassoMinutos == 0 && local.Second == 0;
    }

    public bool DentroDoFuncionamento(Barbearia barbearia, DateTimeOffset inicio, DateTimeOffset fim)
    {
        var data = DateOnly.FromDateTime(ParaLocal(inicio).DateTime);
        var (abre, fecha) = IntervaloDeFuncionamento(barbearia, data);
        return inicio >= abre && fim <= fecha;
    }

    public async Task<List<DateTimeOffset>> HorariosLivresAsync(Barbearia barbearia, int profissionalId, DateOnly data, int duracaoMinutos)
    {
        var (abre, fecha) = IntervaloDeFuncionamento(barbearia, data);
        var ocupados = await OcupadosAsync(profissionalId, abre, fecha);

        var livres = new List<DateTimeOffset>();
        for (var inicio = abre; inicio.AddMinutes(duracaoMinutos) <= fecha; inicio = inicio.AddMinutes(PassoMinutos))
        {
            var fim = inicio.AddMinutes(duracaoMinutos);
            if (!ocupados.Any(o => o.Inicio < fim && o.Fim > inicio))
            {
                livres.Add(ParaLocal(inicio));
            }
        }
        return livres;
    }

    private (DateTimeOffset Abre, DateTimeOffset Fecha) IntervaloDeFuncionamento(Barbearia barbearia, DateOnly data) =>
        (ParaUtc(data.ToDateTime(barbearia.HoraAbertura)), ParaUtc(data.ToDateTime(barbearia.HoraFechamento)));

    public async Task<bool> HorarioOcupadoAsync(int profissionalId, DateTimeOffset inicio, DateTimeOffset fim, int? ignorarAgendamentoId = null) =>
        (await OcupadosAsync(profissionalId, inicio, fim, ignorarAgendamentoId)).Count > 0;

    private async Task<List<(DateTimeOffset Inicio, DateTimeOffset Fim)>> OcupadosAsync(int profissionalId, DateTimeOffset inicio, DateTimeOffset fim, int? ignorarAgendamentoId = null)
    {
        var agendados = await agendas.ListarConfirmadosDoProfissionalAsync(profissionalId);
        var bloqueados = await agendas.ListarBloqueiosDoProfissionalAsync(profissionalId);

        return agendados.Where(a => a.Id != ignorarAgendamentoId).Select(a => (a.DataHoraInicio, a.DataHoraFim))
            .Concat(bloqueados.Select(b => (b.DataHoraInicio, b.DataHoraFim)))
            .Where(o => o.DataHoraInicio < fim && o.DataHoraFim > inicio)
            .ToList();
    }
}
