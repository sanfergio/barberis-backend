using Barbershop.Api.Dtos;
using Barbershop.Api.Exceptions;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;

namespace Barbershop.Api.Services;

public class ServicoService(IServicoRepository servicos, IBarbeariaRepository barbearias, IAgendaRepository agendas)
{
    public async Task<List<ServicoResponse>> ListarAsync(int barbeariaId)
    {
        if (await barbearias.BuscarPublicadaAsync(barbeariaId) is null)
            throw new NaoEncontradoException("Barbearia não encontrada.");
        return (await servicos.ListarAtivosDaBarbeariaAsync(barbeariaId))
            .Select(ServicoResponse.De)
            .ToList();
    }

    public async Task<ServicoResponse> CriarAsync(int barbeariaId, ServicoRequest request, int donoId)
    {
        return await agendas.ExecutarSerializavelAsync(async () =>
        {
            await VerificarDonoAsync(barbeariaId, donoId, "Barbearia não encontrada.");

            var itens = request.EhPacote ? await CriarComposicaoAsync(barbeariaId, request.ServicoIds, null) : new List<PacoteItem>();
            var servico = new Servico
            {
                BarbeariaId = barbeariaId,
                Nome = request.Nome,
                Preco = request.Preco,
                DuracaoMinutos = request.DuracaoMinutos,
                Ativo = request.Ativo,
                EhPacote = request.EhPacote,
                ItensDoPacote = itens
            };
            await servicos.AdicionarAsync(servico);

            return ServicoResponse.De(servico);
        });
    }

    public async Task<ServicoResponse> AtualizarAsync(int barbeariaId, int id, ServicoRequest request, int donoId)
    {
        return await agendas.ExecutarSerializavelAsync(async () =>
        {
            var servico = await servicos.BuscarDaBarbeariaAsync(id, barbeariaId);
            if (servico is null)
            {
                throw new NaoEncontradoException("Serviço não encontrado.");
            }
            await VerificarDonoAsync(barbeariaId, donoId, "Serviço não encontrado.");

            if ((!request.Ativo || request.EhPacote) && !servico.EhPacote && await servicos.TemPacoteAtivoAsync(barbeariaId, id))
                throw new ConflitoException("Este serviço está em um pacote ativo. Edite ou remova o pacote primeiro.");

            var itens = request.EhPacote ? await CriarComposicaoAsync(barbeariaId, request.ServicoIds, id) : new List<PacoteItem>();
            servico.Nome = request.Nome;
            servico.Preco = request.Preco;
            servico.DuracaoMinutos = request.DuracaoMinutos;
            servico.Ativo = request.Ativo;
            servico.EhPacote = request.EhPacote;
            var ids = itens.Select(i => i.Servico.Id).ToHashSet();
            servico.ItensDoPacote.RemoveAll(i => !ids.Contains(i.ServicoId));
            foreach (var item in itens.Where(i => servico.ItensDoPacote.All(atual => atual.ServicoId != i.Servico.Id)))
                servico.ItensDoPacote.Add(item);
            await servicos.SalvarAsync();

            return ServicoResponse.De(servico);
        });
    }

    public async Task RemoverAsync(int barbeariaId, int id, int donoId)
    {
        await agendas.ExecutarSerializavelAsync(async () =>
        {
            await VerificarDonoAsync(barbeariaId, donoId, "Serviço não encontrado.");
            var servico = await servicos.BuscarDaBarbeariaAsync(id, barbeariaId);
            if (servico is null || !servico.Ativo)
                throw new NaoEncontradoException("Serviço não encontrado.");
            if (!servico.EhPacote && await servicos.TemPacoteAtivoAsync(barbeariaId, id))
                throw new ConflitoException("Este serviço está em um pacote ativo. Edite ou remova o pacote primeiro.");
            servico.Ativo = false;
            await servicos.SalvarAsync();
            return true;
        });
    }

    private async Task<List<PacoteItem>> CriarComposicaoAsync(int barbeariaId, List<int>? servicoIds, int? servicoId)
    {
        var ids = (servicoIds ?? []).Distinct().ToList();
        if (ids.Count == 0 || ids.Contains(servicoId ?? 0))
        {
            throw new ValidacaoException("Um pacote precisa de serviços diferentes dele mesmo.");
        }

        var itens = await servicos.ListarAtivosPorIdsAsync(barbeariaId, ids);
        if (itens.Count != ids.Count || itens.Any(i => i.EhPacote))
        {
            throw new ValidacaoException("Todos os serviços do pacote devem existir, estar ativos, não ser pacotes e pertencer a esta barbearia.");
        }

        return itens.Select(i => new PacoteItem { Servico = i }).ToList();
    }

    private async Task VerificarDonoAsync(int barbeariaId, int donoId, string mensagem)
    {
        if (await barbearias.BuscarDoDonoAsync(barbeariaId, donoId) is null)
        {
            throw new NaoEncontradoException(mensagem);
        }
    }
}
