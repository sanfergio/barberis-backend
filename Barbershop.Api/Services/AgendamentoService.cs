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

    public async Task<List<AgendamentoResponse>> ListarDoClienteAsync(int clienteId, string telefone)
    {
        await agendas.ConcluirVencidosAsync(DateTimeOffset.UtcNow);
        var agendamentos = await agendas.ListarDoClienteAsync(clienteId, telefone);

        return agendamentos
            .OrderByDescending(a => a.DataHoraInicio)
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
            notificacoes.Registrar(new NotificacaoAgendamento { AgendamentoId = novo.Id, Tipo = StatusAgendamento.Confirmado, CriadoEmUtc = DateTimeOffset.UtcNow, DataHoraEventoUtc = novo.DataHoraInicio });
            await agendas.SalvarAsync();
            return (novo, barbearia.BarbeiroId);
        });

        notificacoes.Publicar(donoId, agendamento.ClienteId);
        return AgendamentoResponse.De(agendamento, agenda.Fuso);
    }

    public async Task<AgendamentoResponse> CancelarAsync(int id, CancelarAgendamentoRequest request, string telefoneDoToken, int clienteId)
    {
        VerificarTelefone(request.ClienteTelefone, telefoneDoToken);

        return await CancelarAsync(() => BuscarDoClienteAsync(id, clienteId, telefoneDoToken));
    }

    public async Task<AgendamentoResponse> CancelarPeloParceiroAsync(int id, int donoId)
    {
        return await CancelarAsync(() => BuscarDoDonoAsync(id, donoId));
    }

    private async Task<AgendamentoResponse> CancelarAsync(Func<Task<Agendamento>> buscar)
    {
        var (agendamento, donoId) = await agendas.ExecutarSerializavelAsync(async () =>
        {
            var atual = await buscar();
            var barbearia = await BuscarBarbeariaAsync(atual.Profissional.BarbeariaId);
            atual.Status = StatusAgendamento.Cancelado;
            notificacoes.Registrar(new NotificacaoAgendamento { AgendamentoId = atual.Id, Tipo = StatusAgendamento.Cancelado, CriadoEmUtc = DateTimeOffset.UtcNow, DataHoraEventoUtc = atual.DataHoraInicio });
            if (atual.ClienteId == null)
                logger.LogWarning("Agendamento {AgendamentoId} cancelado sem cliente vinculado para notificação por e-mail.", atual.Id);
            await agendas.SalvarAsync();
            return (atual, barbearia.BarbeiroId);
        });

        notificacoes.Publicar(donoId, agendamento.ClienteId);
        return AgendamentoResponse.De(agendamento, agenda.Fuso);
    }

    public async Task<AgendamentoResponse> RemarcarAsync(int id, RemarcarAgendamentoRequest request, string telefoneDoToken, int clienteId)
    {
        VerificarTelefone(request.ClienteTelefone, telefoneDoToken);

        return await RemarcarAsync(() => BuscarParaRemarcarDoClienteAsync(id, clienteId, telefoneDoToken), request.DataHoraInicio);
    }

    public async Task<AgendamentoResponse> RemarcarPeloParceiroAsync(int id, DateTime dataHoraInicio, int donoId)
    {
        return await RemarcarAsync(() => BuscarParaRemarcarDoDonoAsync(id, donoId), dataHoraInicio);
    }

    private async Task<AgendamentoResponse> RemarcarAsync(Func<Task<Agendamento>> buscar, DateTime dataHoraInicio)
    {
        var inicio = agenda.ParaUtc(dataHoraInicio);
        if (inicio <= DateTimeOffset.UtcNow)
            throw new ValidacaoException("Escolha um horário futuro.");
        var (novo, donoId) = await agendas.ExecutarSerializavelAsync(async () =>
        {
            var antigo = await buscar();
            var fim = inicio.AddMinutes(DuracaoTotal(antigo.Itens));
            var barbearia = await BuscarBarbeariaAsync(antigo.Profissional.BarbeariaId);
            VerificarFuncionamento(barbearia, inicio, fim);
            if (await profissionais.BuscarAtivoAsync(antigo.ProfissionalId) is null)
            {
                throw new NaoEncontradoException("Barbeiro não encontrado.");
            }
            if (await agenda.HorarioOcupadoAsync(antigo.ProfissionalId, inicio, fim, antigo.Id))
            {
                throw new ConflitoException(HorarioOcupado);
            }

            var dataAnterior = antigo.DataHoraInicio;
            Agendamento agendamento;
            if (antigo.Status == StatusAgendamento.Confirmado && antigo.DataHoraFim > DateTimeOffset.UtcNow)
            {
                await notificacoes.PreservarHorariosAsync(antigo.Id);
                antigo.DataHoraInicio = inicio;
                antigo.DataHoraFim = fim;
                antigo.LembreteEnviadoEmUtc = null;
                antigo.LembreteReservadoAteUtc = null;
                agendamento = antigo;
            }
            else
            {
                if (antigo.Status == StatusAgendamento.Confirmado)
                    antigo.Status = StatusAgendamento.Concluido;
                agendamento = new Agendamento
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
            }
            notificacoes.Registrar(new NotificacaoAgendamento
            {
                AgendamentoId = antigo.Id,
                NovoAgendamentoId = agendamento.Id == antigo.Id ? null : agendamento.Id,
                Tipo = StatusAgendamento.Remarcado,
                CriadoEmUtc = DateTimeOffset.UtcNow,
                DataHoraEventoUtc = inicio,
                DataHoraAnteriorUtc = dataAnterior
            });
            await agendas.SalvarAsync();
            if (antigo.ClienteId == null)
                logger.LogWarning("Agendamento {AgendamentoId} remarcado sem cliente vinculado para notificação por e-mail.", antigo.Id);
            return (agendamento, barbearia.BarbeiroId);
        });

        notificacoes.Publicar(donoId, novo.ClienteId);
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

    private async Task<Agendamento> BuscarDoClienteAsync(int id, int clienteId, string telefone) =>
        await agendas.BuscarConfirmadoDoClienteAsync(id, clienteId, telefone)
            ?? throw new NaoEncontradoException("Agendamento não encontrado.");

    private async Task<Agendamento> BuscarDoDonoAsync(int id, int donoId) =>
        await agendas.BuscarConfirmadoDoDonoAsync(id, donoId)
            ?? throw new NaoEncontradoException("Agendamento não encontrado.");

    private async Task<Agendamento> BuscarParaRemarcarDoClienteAsync(int id, int clienteId, string telefone) =>
        await agendas.BuscarDoClienteAsync(id, clienteId, telefone)
            ?? throw new NaoEncontradoException("Agendamento não encontrado.");

    private async Task<Agendamento> BuscarParaRemarcarDoDonoAsync(int id, int donoId) =>
        await agendas.BuscarDoDonoAsync(id, donoId)
            ?? throw new NaoEncontradoException("Agendamento não encontrado.");
}
