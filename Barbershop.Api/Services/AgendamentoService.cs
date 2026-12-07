using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class AgendamentoService(
    IAgendaRepository agendas,
    IBarbeariaRepository barbearias,
    IProfissionalRepository profissionais,
    IServicoRepository servicos,
    AgendaService agenda,
    INotificacoesService notificacoes,
    ILogger<AgendamentoService> logger)
{
    private const string HorarioOcupado = "Horário já ocupado.";

    public async Task<List<AgendamentoResponse>> ListarDoClienteAsync(string telefone)
    {
        var agora = DateTimeOffset.UtcNow;
        var agendamentos = await agendas.ListarConfirmadosDoClienteAsync(telefone);

        return agendamentos
            .Where(a => a.DataHoraInicio >= agora)
            .OrderBy(a => a.DataHoraInicio)
            .Select(a => AgendamentoResponse.De(a, agenda.Fuso))
            .ToList();
    }

    public async Task<List<DateTimeOffset>> HorariosDisponiveisAsync(int profissionalId, DateOnly data, List<int> servicoIds)
    {
        var (profissional, escolhidos) = await BuscarProfissionalEServicosAsync(profissionalId, servicoIds);
        var barbearia = await BuscarBarbeariaAsync(profissional.BarbeariaId);
        if (!barbearia.AdsStatus)
            throw new NaoEncontradoException("Barbearia não encontrada.");

        return await agenda.HorariosLivresAsync(barbearia, profissional.Id, data, escolhidos.Sum(s => s.DuracaoMinutos));
    }

    public async Task<AgendamentoResponse> CriarAsync(AgendamentoRequest request, string telefoneDoToken, int clienteId)
    {
        VerificarTelefone(request.ClienteTelefone, telefoneDoToken);

        var inicio = agenda.ParaUtc(request.DataHoraInicio);

        var (agendamento, donoId) = await agendas.ExecutarSerializavelAsync(async () =>
        {
            var (profissional, escolhidos) = await BuscarProfissionalEServicosAsync(request.ProfissionalId, request.ServicoIds);
            var itens = CriarItens(escolhidos);
            var fim = inicio.AddMinutes(DuracaoTotal(itens));
            var barbearia = await barbearias.BuscarPublicadaAsync(profissional.BarbeariaId);
            if (barbearia is null)
                throw new NaoEncontradoException("Barbearia não encontrada.");
            VerificarFuncionamento(barbearia, inicio, fim);
            if (await agenda.HorarioOcupadoAsync(profissional.Id, inicio, fim))
            {
                throw new ConflitoException(HorarioOcupado);
            }

            var novo = new Agendamento
            {
                ClienteId = clienteId,
                ClienteNome = request.ClienteNome,
                ClienteTelefone = request.ClienteTelefone,
                ProfissionalId = profissional.Id,
                Profissional = profissional,
                Itens = itens,
                DataHoraInicio = inicio,
                DataHoraFim = fim,
                Status = StatusAgendamento.Confirmado,
                CriadoEm = DateTimeOffset.UtcNow
            };
            await SalvarNovoAsync(novo);
            notificacoes.Registrar(new NotificacaoAgendamento { AgendamentoId = novo.Id, Tipo = StatusAgendamento.Confirmado, CriadoEmUtc = DateTimeOffset.UtcNow });
            await agendas.SalvarAsync();
            return (novo, barbearia.BarbeiroId);
        });

        notificacoes.Publicar(donoId);
        return AgendamentoResponse.De(agendamento, agenda.Fuso);
    }

    public async Task<AgendamentoResponse> CancelarAsync(int id, CancelarAgendamentoRequest request, string telefoneDoToken)
    {
        VerificarTelefone(request.ClienteTelefone, telefoneDoToken);

        var agendamento = await BuscarDoClienteAsync(id, telefoneDoToken);
        var barbearia = await BuscarBarbeariaAsync(agendamento.Profissional.BarbeariaId);
        agendamento.Status = StatusAgendamento.Cancelado;
        notificacoes.Registrar(new NotificacaoAgendamento { AgendamentoId = agendamento.Id, Tipo = StatusAgendamento.Cancelado, CriadoEmUtc = DateTimeOffset.UtcNow });
        if (agendamento.ClienteId == null)
            logger.LogWarning("Agendamento {AgendamentoId} cancelado sem cliente vinculado para notificação por e-mail.", agendamento.Id);
        await agendas.SalvarAsync();

        notificacoes.Publicar(barbearia.BarbeiroId);
        return AgendamentoResponse.De(agendamento, agenda.Fuso);
    }

    public async Task<AgendamentoResponse> RemarcarAsync(int id, RemarcarAgendamentoRequest request, string telefoneDoToken)
    {
        VerificarTelefone(request.ClienteTelefone, telefoneDoToken);

        var antigo = await BuscarDoClienteAsync(id, telefoneDoToken);
        var inicio = agenda.ParaUtc(request.DataHoraInicio);
        var fim = inicio.AddMinutes(DuracaoTotal(antigo.Itens));
        var barbearia = await BuscarBarbeariaAsync(antigo.Profissional.BarbeariaId);
        VerificarFuncionamento(barbearia, inicio, fim);

        var novo = await agendas.ExecutarSerializavelAsync(async () =>
        {
            if (await profissionais.BuscarAtivoAsync(antigo.ProfissionalId) is null)
            {
                throw new NaoEncontradoException("Barbeiro não encontrado.");
            }
            antigo.Status = StatusAgendamento.Remarcado;
            await agendas.SalvarAsync();

            if (await agenda.HorarioOcupadoAsync(antigo.ProfissionalId, inicio, fim))
            {
                throw new ConflitoException(HorarioOcupado);
            }

            var agendamento = new Agendamento
            {
                ClienteId = antigo.ClienteId,
                ClienteNome = antigo.ClienteNome,
                ClienteTelefone = antigo.ClienteTelefone,
                ProfissionalId = antigo.ProfissionalId,
                Profissional = antigo.Profissional,
                Itens = CopiarItens(antigo.Itens),
                DataHoraInicio = inicio,
                DataHoraFim = fim,
                Status = StatusAgendamento.Confirmado,
                CriadoEm = DateTimeOffset.UtcNow
            };
            await SalvarNovoAsync(agendamento);
            notificacoes.Registrar(new NotificacaoAgendamento
            {
                AgendamentoId = antigo.Id,
                NovoAgendamentoId = agendamento.Id,
                Tipo = StatusAgendamento.Remarcado,
                CriadoEmUtc = DateTimeOffset.UtcNow
            });
            await agendas.SalvarAsync();
            if (antigo.ClienteId == null)
                logger.LogWarning("Agendamento {AgendamentoId} remarcado sem cliente vinculado para notificação por e-mail.", antigo.Id);
            return agendamento;
        });

        notificacoes.Publicar(barbearia.BarbeiroId);
        return AgendamentoResponse.De(novo, agenda.Fuso);
    }

    private static List<AgendamentoItem> CriarItens(List<Servico> escolhidos) =>
        escolhidos.Select(s => new AgendamentoItem
        {
            ServicoId = s.Id,
            Servico = s,
            Nome = s.Nome,
            Preco = s.Preco,
            DuracaoMinutos = s.DuracaoMinutos
        }).ToList();

    private static List<AgendamentoItem> CopiarItens(List<AgendamentoItem> itens) =>
        itens.Select(i => new AgendamentoItem
        {
            ServicoId = i.ServicoId,
            Nome = i.Nome,
            Preco = i.Preco,
            DuracaoMinutos = i.DuracaoMinutos
        }).ToList();

    private static int DuracaoTotal(List<AgendamentoItem> itens) => itens.Sum(i => i.DuracaoMinutos);

    private static void VerificarTelefone(string telefoneInformado, string telefoneDoToken)
    {
        if (telefoneInformado != telefoneDoToken)
        {
            throw new ProibidoException("Telefone não corresponde ao cliente autenticado.");
        }
    }

    private void VerificarFuncionamento(Barbearia barbearia, DateTimeOffset inicio, DateTimeOffset fim)
    {
        if (!agenda.EhInicioValido(inicio) || !agenda.DentroDoFuncionamento(barbearia, inicio, fim))
        {
            throw new ValidacaoException("Horário fora do funcionamento.");
        }
    }

    private async Task SalvarNovoAsync(Agendamento agendamento) =>
        await agendas.AdicionarAgendamentoAsync(agendamento);

    private async Task<(Profissional Profissional, List<Servico> Servicos)> BuscarProfissionalEServicosAsync(int profissionalId, List<int> servicoIds)
    {
        var profissional = await profissionais.BuscarAtivoAsync(profissionalId)
            ?? throw new NaoEncontradoException("Barbeiro não encontrado.");
        var ids = servicoIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            throw new ValidacaoException("Selecione ao menos um serviço.");
        }

        var escolhidos = await servicos.ListarAtivosPorIdsAsync(profissional.BarbeariaId, ids);
        if (escolhidos.Count != ids.Count)
        {
            throw new NaoEncontradoException("Serviço não encontrado.");
        }

        return (profissional, escolhidos);
    }

    private async Task<Barbearia> BuscarBarbeariaAsync(int id) =>
        await barbearias.BuscarAsync(id) ?? throw new NaoEncontradoException("Barbearia não encontrada.");

    private async Task<Agendamento> BuscarDoClienteAsync(int id, string telefone) =>
        await agendas.BuscarConfirmadoDoClienteAsync(id, telefone)
            ?? throw new NaoEncontradoException("Agendamento não encontrado.");
}
