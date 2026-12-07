using System.Data;
using Barbershop.Api.Data;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Api.Repositories;

public class AgendaRepository(AppDbContext db) : IAgendaRepository
{
    public Task<List<Agendamento>> ListarDoClienteAsync(int clienteId, string telefone) =>
        IncluirAgendamento(db.Agendamentos)
            .Where(a => (a.ClienteId == clienteId || (a.ClienteId == null && a.ClienteTelefone == telefone)) && a.Status != StatusAgendamento.Remarcado)
            .ToListAsync();

    public Task<int> ConcluirVencidosAsync(DateTimeOffset agora, CancellationToken cancellationToken = default) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Agendamentos\" SET \"Status\" = {StatusAgendamento.Concluido} WHERE \"Status\" = {StatusAgendamento.Confirmado} AND \"DataHoraFim\" <= {agora}",
            cancellationToken);

    public Task<Agendamento?> BuscarConfirmadoDoClienteAsync(int id, int clienteId, string telefone) =>
        IncluirAgendamento(db.Agendamentos)
            .FirstOrDefaultAsync(a => a.Id == id && (a.ClienteId == clienteId || (a.ClienteId == null && a.ClienteTelefone == telefone)) && a.Status == StatusAgendamento.Confirmado);

    public Task<Agendamento?> BuscarConfirmadoDoDonoAsync(int id, int donoId) =>
        IncluirAgendamento(db.Agendamentos)
            .FirstOrDefaultAsync(a => a.Id == id && a.Profissional.Barbearia.BarbeiroId == donoId && a.Status == StatusAgendamento.Confirmado);

    public Task<Agendamento?> BuscarDoClienteAsync(int id, int clienteId, string telefone) =>
        IncluirAgendamento(db.Agendamentos)
            .FirstOrDefaultAsync(a => a.Id == id && (a.ClienteId == clienteId || (a.ClienteId == null && a.ClienteTelefone == telefone)) && a.Status != StatusAgendamento.Remarcado);

    public Task<Agendamento?> BuscarDoDonoAsync(int id, int donoId) =>
        IncluirAgendamento(db.Agendamentos)
            .FirstOrDefaultAsync(a => a.Id == id && a.Profissional.Barbearia.BarbeiroId == donoId && a.Status != StatusAgendamento.Remarcado);

    public Task<List<Agendamento>> ListarConfirmadosDoProfissionalAsync(int profissionalId) =>
        IncluirAgendamento(db.Agendamentos)
            .Where(a => a.ProfissionalId == profissionalId && a.Status == StatusAgendamento.Confirmado)
            .ToListAsync();

    public Task<List<Agendamento>> ListarDoProfissionalAsync(int profissionalId) =>
        IncluirAgendamento(db.Agendamentos)
            .Where(a => a.ProfissionalId == profissionalId && a.Status != StatusAgendamento.Remarcado)
            .ToListAsync();

    public Task<List<Agendamento>> ListarConfirmadosDoDonoAsync(int donoId, CancellationToken cancellationToken) =>
        IncluirAgendamento(db.Agendamentos)
            .Include(a => a.Profissional.Barbearia)
            .Where(a => a.Profissional.Barbearia.BarbeiroId == donoId && a.Status == StatusAgendamento.Confirmado)
            .ToListAsync(cancellationToken);

    public Task<List<BloqueioHorario>> ListarBloqueiosDoProfissionalAsync(int profissionalId) =>
        db.BloqueiosHorario.Where(b => b.ProfissionalId == profissionalId).ToListAsync();

    public Task<BloqueioHorario?> BuscarBloqueioAsync(int id) =>
        db.BloqueiosHorario.FirstOrDefaultAsync(b => b.Id == id);

    public async Task AdicionarAgendamentoAsync(Agendamento agendamento)
    {
        db.Agendamentos.Add(agendamento);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new ConflitoException("Horário já ocupado.");
        }
    }

    public async Task AdicionarBloqueioAsync(BloqueioHorario bloqueio)
    {
        db.BloqueiosHorario.Add(bloqueio);
        await db.SaveChangesAsync();
    }

    public async Task RemoverBloqueioAsync(BloqueioHorario bloqueio)
    {
        db.BloqueiosHorario.Remove(bloqueio);
        await db.SaveChangesAsync();
    }

    public async Task SalvarAsync() => await db.SaveChangesAsync();

    public async Task<T> ExecutarSerializavelAsync<T>(Func<Task<T>> operacao)
    {
        using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var resultado = await operacao();
        await transacao.CommitAsync();
        return resultado;
    }

    private static IQueryable<Agendamento> IncluirAgendamento(IQueryable<Agendamento> consulta) =>
        consulta.Include(a => a.Profissional).Include(a => a.Itens);
}
